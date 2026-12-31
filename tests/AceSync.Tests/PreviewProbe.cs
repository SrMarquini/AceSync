using AceSync.Core;
using AceSync.Windows;
using System.Diagnostics;
using System.Windows;
using System.Windows.Threading;
using System.Windows.Media.Imaging;

internal static class PreviewProbe
{
    internal static void Run(int seconds,int delay=0)
    {
        using var bridge = new Mirract();
        var phones=bridge.List(default).GetAwaiter().GetResult();
        var phone=LiveRules.Select(phones,null);
        if (phone==null || !phone.Capturing || phones.Count(p=>p.Capturing)!=1)
            throw new InvalidOperationException("Inicie uma única prévia USB.");
        var source=SurfaceTarget.Find(phone.Geometry) ?? throw new InvalidOperationException("Prévia do Mirract não localizada.");
        Console.WriteLine($"Janela {source.Width}x{source.Height} · recorte {source.Crop.Width}x{source.Crop.Height}");
        var dispatcher=Dispatcher.CurrentDispatcher;
        var loop=new DispatcherFrame();
        var started=Stopwatch.StartNew();
        var ages=new List<double>();
        var times=new List<double>();
        int changes=0;
        byte[]? previous=null;
        void Receive(WriteableBitmap image,double ms)
        {
            if (started.Elapsed.TotalSeconds<1) return;
            ages.Add(ms);
            times.Add(started.Elapsed.TotalMilliseconds);
            // Compare 16 scanlines in memory. No image, name or device ID is stored.
            int stride=image.PixelWidth*4;
            byte[] sample=new byte[stride*16];
            for (int i=0;i<16;i++)
                image.CopyPixels(new Int32Rect(0,(2*i+1)*image.PixelHeight/32,image.PixelWidth,1),sample,stride,stride*i);
            if(previous!=null && !sample.AsSpan().SequenceEqual(previous))changes++;
            previous=sample;
        }
        using var preview=new FastPreview(dispatcher,source,phone.Geometry,Receive,delay);
        var timer=new DispatcherTimer {Interval=TimeSpan.FromMilliseconds(200)};
        timer.Tick+=(_,_)=> { if(started.Elapsed.TotalSeconds>=seconds+1 || preview.Failed)loop.Continue=false; };
        timer.Start();
        Dispatcher.PushFrame(loop);
        timer.Stop();
        Console.WriteLine($"Falha={preview.Failed} · quadros={times.Count}");
        if (preview.Failed || times.Count<2) throw new InvalidOperationException("Amostra insuficiente");
        ages.Sort();
        var duration=started.Elapsed.TotalSeconds-1;
        Console.WriteLine($"Período={duration:F2}s · FPS entregues={times.Count/duration:F1} · alterações/s={changes/duration:F1} · cópia p50={ages[ages.Count/2]:F1} ms p95={ages[(int)(ages.Count*.95)]:F1} ms");
    }
}
