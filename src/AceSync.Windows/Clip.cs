using System.Diagnostics;
using System.IO;
using System.Threading.Channels;
using Microsoft.Win32;

namespace AceSync.Windows;

// PNGs already supplied by Mirract. A slow encoder cannot block the WPF thread.
internal sealed class Clip
{
    private readonly Channel<byte[]> frames = Channel.CreateBounded<byte[]>(new BoundedChannelOptions(2)
        { SingleReader=true, FullMode=BoundedChannelFullMode.DropOldest });
    private readonly Process encoder;
    private readonly Task<bool> writer;

    public Clip(string path)
    {
        var exe = Path.Combine(Mirract.ProgramFolder,"tools","ffmpeg","ffmpeg.exe");
        var start = new ProcessStartInfo(exe) { UseShellExecute=false,RedirectStandardInput=true,CreateNoWindow=true, WorkingDirectory=Path.GetDirectoryName(exe)! };
        foreach (string arg in new[] {"-nostdin","-hide_banner","-loglevel","error","-n","-use_wallclock_as_timestamps","1","-f","image2pipe","-framerate","30","-c:v","png","-i","pipe:0","-an","-vf","pad=ceil(iw/2)*2:ceil(ih/2)*2","-fps_mode","vfr","-c:v","libx264","-pix_fmt","yuv420p","-preset","ultrafast","-crf","20","-movflags","+faststart",path})
            start.ArgumentList.Add(arg);
        encoder = Process.Start(start) ?? throw new IOException();
        writer = Task.Run(Encode);
    }

    private async Task<bool> Encode()
    {
        try
        {
            await foreach (var bytes in frames.Reader.ReadAllAsync())
                await encoder.StandardInput.BaseStream.WriteAsync(bytes);
            encoder.StandardInput.Close();
            await encoder.WaitForExitAsync();
            return encoder.ExitCode == 0;
        }
        catch (IOException) { return false; }
        finally { encoder.Dispose(); }
    }

    public bool Offer(byte[] bytes) => !writer.IsCompleted && frames.Writer.TryWrite(bytes);
    public Task<bool> Finish() { frames.Writer.TryComplete(); return writer; }
}

public partial class MainWindow
{
    private Task finishing = Task.CompletedTask;
    private void StartClip()
    {
        if (lastFrame == null || cameraBusy) return;
        var save = new SaveFileDialog {Title="Gravar a prévia sem áudio · escolha um novo arquivo",
            Filter="Vídeo sem áudio|*.mp4",FileName=$"AceSync-{DateTime.Now:yyyyMMdd-HHmmss}.mp4"};
        if (save.ShowDialog(this) != true || lastFrame == null) return;
        if (File.Exists(save.FileName)) { Notify("Escolha um nome novo. Nenhum vídeo foi substituído."); return; }
        try
        {
            clip = new Clip(save.FileName);
            clip.Offer(lastFrame.Bytes);
            Journal("Gravação da prévia sem áudio iniciada");
            RenderLive();
        }
        catch { Notify("Verifique o FFmpeg na instalação do Mirract."); }
    }

    private Task FinishClip()
    {
        if (clip == null) return finishing;
        var current = clip;
        clip = null;
        finishing = StopEncoder(current);
        return finishing;
    }

    private async Task StopEncoder(Clip current)
    {
        cameraBusy = true;
        bool ok = false;
        try { ok = await current.Finish().WaitAsync(TimeSpan.FromSeconds(10)); }
        catch (Exception) { /* Failure is surfaced to the user below. */ }
        cameraBusy = false;
        string result = ok ? "Vídeo da prévia salvo sem áudio" : "Falha ao finalizar o vídeo";
        Journal(result);
        if (physical) { RenderLive(); Notify(result); }
    }
}
