using System.Diagnostics;
using System.IO;
using System.Runtime.InteropServices;
using System.Windows;
using System.Windows.Media;
using System.Windows.Media.Imaging;
using System.Windows.Threading;
using AceSync.Core;
using Vortice.Direct3D;
using Vortice.Direct3D11;
using Vortice.DXGI;
using Vortice.Mathematics;
using Windows.Graphics.Capture;
using Windows.Graphics.DirectX;
using Windows.Graphics.DirectX.Direct3D11;
using WinRT;
using MapFlags = Vortice.Direct3D11.MapFlags;

namespace AceSync.Windows;

internal readonly record struct SurfaceTarget(nint Window,nint Host,int PID,int Width,int Height,Int32Rect Crop)
{
    [StructLayout(LayoutKind.Sequential)]
    private struct Rect { public int Left,Top,Right,Bottom; }
    private delegate bool Visitor(nint hwnd, nint data);
    [DllImport("user32")] private static extern bool EnumChildWindows(nint root,Visitor callback,nint data);
    [DllImport("user32")] private static extern bool IsWindowVisible(nint window);
    [DllImport("user32")] private static extern bool IsIconic(nint window);
    [DllImport("user32")] private static extern bool GetWindowRect(nint hwnd,out Rect rect);
    [DllImport("user32")] private static extern int GetWindowThreadProcessId(nint hwnd,out int pid);
    [DllImport("user32",CharSet=CharSet.Unicode)] private static extern nint GetPropW(nint hwnd,string name);
    [DllImport("dwmapi")] private static extern int DwmGetWindowAttribute(nint hwnd,int key,out Rect rect,int size);

    public static SurfaceTarget? Find(FrameSize frame)
    {
        var found = new List<SurfaceTarget>();
        foreach (var p in Process.GetProcessesByName("iPhoneMirror"))
        using (p)
        {
            if (!string.Equals(p.MainModule?.FileName,Path.Combine(Mirract.ProgramFolder,"iPhoneMirror.exe"),
                StringComparison.OrdinalIgnoreCase)) continue;
            var hwnd=p.MainWindowHandle;
            if (hwnd==0 || IsIconic(hwnd) || !IsWindowVisible(hwnd)) continue;
            EnumChildWindows(hwnd,(host,_) =>
            {
                if (TryRead(hwnd,host,p.Id,frame) is { } target) found.Add(target);
                return true;
            },0);
        }
        return found.Count==1 ? found[0] : null;
    }

    public bool Valid(FrameSize frame) => TryRead(Window,Host,PID,frame)==this;
    private static SurfaceTarget? TryRead(nint window,nint host,int expected,FrameSize frame)
    {
        if (!IsWindowVisible(host) || IsIconic(window) || GetPropW(host,"iPhoneMirrorMainPreview")==0) return null;
        GetWindowThreadProcessId(host,out int pid);
        GetWindowThreadProcessId(window,out int owner);
        if (pid!=expected || owner!=pid) return null;
        var packed=(uint)GetPropW(host,"iPhoneMirrorAppliedPreviewGeometry");
        if ((packed>>16)!=frame.Width || (packed&65535)!=frame.Height) return null;
        if (!GetWindowRect(host,out var h) || DwmGetWindowAttribute(window,9,out var r,16)!=0) return null;
        int w=h.Right-h.Left, height=h.Bottom-h.Top;
        if (w<64 || height<64 || (long)w*height>8_500_000 || h.Left<r.Left || h.Top<r.Top || h.Right>r.Right || h.Bottom>r.Bottom ||
            Math.Abs((double)w*frame.Height/(height*frame.Width)-1)>.15) return null;
        return new(window,host,pid,r.Right-r.Left,r.Bottom-r.Top,new(h.Left-r.Left,h.Top-r.Top,w,height));
    }
}

/// <summary>One Windows capture source, two frame buffers, at most one outstanding WPF render.</summary>
internal sealed class FastPreview : IDisposable
{
    [ComImport,Guid("3628E81B-3CAC-4C60-B7F4-23CE0E0C3356"),InterfaceType(ComInterfaceType.InterfaceIsIUnknown)]
    private interface ICaptureInterop
    {
        [PreserveSig] int CreateForWindow(nint window,ref Guid iid,out nint item);
    }
    [ComImport,Guid("A9B3D012-3DF2-4EE3-B8D1-8695F457D3C1"),InterfaceType(ComInterfaceType.InterfaceIsIUnknown)]
    private interface ISurfaceAccess
    {
        [PreserveSig] int GetInterface(ref Guid iid,out nint result);
    }
    [DllImport("d3d11.dll")]
    private static extern int CreateDirect3D11DeviceFromDXGIDevice(nint dxgi,out nint device);

    private readonly Dispatcher ui;
    private readonly SurfaceTarget target;
    private readonly FrameSize geometry;
    private readonly Action<WriteableBitmap,double> present;
    private readonly object gate=new();
    private readonly byte[] pixels;
    private ID3D11Device? gpu;
    private ID3D11DeviceContext? context;
    private IDirect3DDevice? device;
    private ID3D11Texture2D? buffer;
    private Direct3D11CaptureFramePool? pool;
    private GraphicsCaptureSession? session;
    private GraphicsCaptureItem? item;
    private WriteableBitmap? bitmap;
    private volatile bool stopped;
    private int pending;
    private readonly VideoDelay delay;
    private readonly DispatcherTimer? flush;
    private double copyMs;
    private long lastSource;
    private volatile bool failed;
    public bool Failed { get => failed; private set => failed=value; }
    public long LastFrame { get; private set; }=Environment.TickCount64;
    public string Resolution => $"{target.Crop.Width} × {target.Crop.Height}";
    public bool IsCurrent(FrameSize frame) => frame==geometry && !Failed && target.Valid(frame) &&
        Environment.TickCount64-LastFrame<1800;

    internal FastPreview(Dispatcher dispatcher,SurfaceTarget source,FrameSize frame,Action<WriteableBitmap,double> display, int delayMs=0)
    {
        ui=dispatcher;
        delay=new VideoDelay(delayMs);
        if (delayMs>0)
        {
            flush=new DispatcherTimer(DispatcherPriority.Render,dispatcher) { Interval=TimeSpan.FromMilliseconds(8) };
            flush.Tick+=(_,_)=>Flush();
        }
        target=source;
        geometry=frame;
        present=display;
        var rect=source.Crop;
        pixels=new byte[checked(rect.Width*rect.Height*4)];
        try
        {
            if (!GraphicsCaptureSession.IsSupported()) throw new NotSupportedException();
            var factory=GraphicsCaptureItem.As<ICaptureInterop>();
            Guid iid=new("79C3F95B-31F7-4EC2-A464-632EF5D30760");
            Marshal.ThrowExceptionForHR(factory.CreateForWindow(source.Window,ref iid,out var handle));
            try { item=GraphicsCaptureItem.FromAbi(handle); } finally { Marshal.Release(handle); }
            D3D11.D3D11CreateDevice(null,DriverType.Hardware,DeviceCreationFlags.BgraSupport,
                new[]{FeatureLevel.Level_11_0},out gpu,out context).CheckError();
            using var dxgi=gpu.QueryInterface<IDXGIDevice>();
            Marshal.ThrowExceptionForHR(CreateDirect3D11DeviceFromDXGIDevice(dxgi.NativePointer,out var ptr));
            try { device=MarshalInterface<IDirect3DDevice>.FromAbi(ptr); } finally { Marshal.Release(ptr); }
            buffer=gpu.CreateTexture2D(new Texture2DDescription(Format.B8G8R8A8_UNorm,(uint)rect.Width,(uint)rect.Height,
                1,1,BindFlags.None,ResourceUsage.Staging,CpuAccessFlags.Read));
            pool=Direct3D11CaptureFramePool.CreateFreeThreaded(device,DirectXPixelFormat.B8G8R8A8UIntNormalized,2,item.Size);
            session=pool.CreateCaptureSession(item);
            session.IsCursorCaptureEnabled=false;
            if (OperatingSystem.IsWindowsVersionAtLeast(10,0,26100) &&
                global::Windows.Foundation.Metadata.ApiInformation.IsPropertyPresent("Windows.Graphics.Capture.GraphicsCaptureSession","MinUpdateInterval"))
                session.MinUpdateInterval=TimeSpan.Zero;
            pool.FrameArrived+=Arrived;
            session.StartCapture();
        }
        catch { Dispose(); throw; }
    }

    private void Arrived(Direct3D11CaptureFramePool sender,object args)
    {
        lock(gate)
        {
            if (stopped || Failed) return;
            try
            {
                var arrival=Stopwatch.GetTimestamp();
                using var frame=sender.TryGetNextFrame();
                if (frame==null || Volatile.Read(ref pending)!=0) return;
                long stamp=frame.SystemRelativeTime.Ticks;
                if (stamp<=lastSource) return;
                lastSource=stamp;
                if (frame.ContentSize.Width!=target.Width || frame.ContentSize.Height!=target.Height ||
                    !target.Valid(geometry)) { Failed=true; return; }
                var r=target.Crop;
                var access=frame.Surface.As<ISurfaceAccess>();
                var iid=typeof(ID3D11Texture2D).GUID;
                Marshal.ThrowExceptionForHR(access.GetInterface(ref iid,out var raw));
                using var tex=new ID3D11Texture2D(raw);
                var desc=tex.Description;
                if (desc.Width<r.X+r.Width || desc.Height<r.Y+r.Height) { Failed=true;return; }
                context!.CopySubresourceRegion(buffer!,0,0,0,0,tex,0,new Box(r.X,r.Y,0,r.X+r.Width,r.Y+r.Height,1));
                context.Map(buffer!,0,MapMode.Read,MapFlags.None,out var mapped).CheckError();
                try
                {
                    int stride=r.Width*4;
                    for(int y=0;y<r.Height;y++)
                        Marshal.Copy(mapped.DataPointer+y*(int)mapped.RowPitch,pixels,y*stride,stride);
                }
                finally { context.Unmap(buffer!,0); }
                Interlocked.Exchange(ref pending,1);
                ui.BeginInvoke(DispatcherPriority.Render,() =>
                {
                    try
                    {
                        if (stopped || Failed || !target.Valid(geometry)) return;
                        double age=Stopwatch.GetElapsedTime(arrival).TotalMilliseconds;
                        if (age>150) return;
                        LastFrame=Environment.TickCount64;
                        copyMs=age;
                        if (delay.Milliseconds==0) Paint(pixels);
                        else
                        {
                            Flush();
                            if (delay.QueueFrame(pixels,(long)(Stopwatch.GetTimestamp()/ticksPerMs))) flush!.Start();
                        }
                    }
                    catch { Failed=true; }
                    finally { Interlocked.Exchange(ref pending,0); }
                });
            }
            catch { Failed=true; }
        }
    }

    private static readonly double ticksPerMs=Stopwatch.Frequency/1000d;
    private void Paint(byte[] data)
    {
        var before=Stopwatch.GetTimestamp();
        var r=target.Crop;
        bitmap??=new WriteableBitmap(r.Width,r.Height,96,96,PixelFormats.Bgr32,null);
        bitmap.WritePixels(new Int32Rect(0,0,r.Width,r.Height),data,r.Width*4,0);
        present(bitmap,copyMs+Stopwatch.GetElapsedTime(before).TotalMilliseconds);
    }

    private void Flush()
    {
        if (stopped || Failed || !target.Valid(geometry)) { flush?.Stop(); return; }
        try { delay.PresentDue((long)(Stopwatch.GetTimestamp()/ticksPerMs),Paint); }
        catch { Failed=true; }
        if (delay.Count==0) flush?.Stop();
    }

    public void Dispose()
    {
        lock (gate) { if(stopped)return; stopped=true; }
        flush?.Stop();
        if(pool!=null)pool.FrameArrived-=Arrived;
        session?.Dispose();pool?.Dispose();buffer?.Dispose();device?.Dispose();context?.Dispose();gpu?.Dispose();
    }
}
