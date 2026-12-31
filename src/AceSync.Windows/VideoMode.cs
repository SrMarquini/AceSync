using AceSync.Core;
using System.Diagnostics;
using System.Windows;
using System.Windows.Media.Imaging;

namespace AceSync.Windows;

public partial class MainWindow
{
    private FastPreview? accelerated;
    private bool preferFast = true;
    private bool singleCapture;
    private long retryAfter;
    private long nextReadout;
    private readonly Queue<double> transfer = new();
    private long startedFast;
    private int fastFrames;
    private int videoDelay;
    private string VideoLabel => videoDelay==0 ? "GPU · JANELA" : $"GPU · +{videoDelay} ms";

    private void ChooseDelay()
    {
        var answer = Ask("Sincronismo da prévia",
            $"Atraso do vídeo em observação · {videoDelay} ms. Se o som chega depois da imagem, atrase o vídeo. Se chega antes, use zero e confira o áudio no Mirract. Não altera a gravação.",
            "0 ms","16 ms","33 ms","50 ms","83 ms","100 ms","150 ms");
        if (answer==null || !int.TryParse(answer.Split(' ')[0],out var value)) return;
        StopFast();
        videoDelay=value;
        preferFast=true;
        retryAfter=0;
        Journal($"Compensação de vídeo · {value} ms");
    }

    private void StopFast(bool cooldown = false)
    {
        if (cooldown) retryAfter = Environment.TickCount64 + 5000;
        var old = accelerated;
        if (old == null) return;
        accelerated = null;
        old.Dispose();
        if (fastFrames > 0)
        {
            double elapsed = (Stopwatch.GetTimestamp()-startedFast)/(double)Stopwatch.Frequency;
            Journal($"Prévia direta · {fastFrames} quadros em {elapsed:F1} s");
        }
        samples.Clear();
        transfer.Clear();
        Feed.Source = null;
        GraphRange.Text = "PNG";
        GraphRange.ToolTip = null;
        LatencyLabel.Text = "PNG · ms";
        Fps.Text = Latency.Text = "—";
    }

    private bool DirectActive()
    {
        if (!preferFast || !singleCapture || frameSize == null || manual != null || taking ||
            clip != null || cameraBusy || paused || WindowState == WindowState.Minimized)
        {
            StopFast();
            return false;
        }
        if (accelerated != null)
        {
            if (accelerated.IsCurrent(frameSize)) return true;
            StopFast(true);
            Journal("Prévia direta interrompida · usando PNG");
            return false;
        }
        if (Environment.TickCount64 < retryAfter) return false;
        try
        {
            retryAfter = Environment.TickCount64 + 5000;
            if (SurfaceTarget.Find(frameSize) is not { } target) return false;
            fastFrames=0;
            startedFast=Stopwatch.GetTimestamp();
            nextReadout=0;
            samples.Clear();
            transfer.Clear();
            accelerated = new FastPreview(Dispatcher,target,frameSize,DisplayDirect,videoDelay);
            Journal($"Recorte GPU · {target.Crop.Width} × {target.Crop.Height}");
            return true;
        }
        catch (Exception)
        {
            retryAfter = Environment.TickCount64 + 30000;
            Journal("Captura do Windows indisponível · usando PNG");
            return false;
        }
    }

    private void DisplayDirect(WriteableBitmap image,double milliseconds)
    {
        if (accelerated == null || paused || !physical || manual != null || closing) return;
        Feed.Source=image;
        fastFrames++;
        lastPaint=Environment.TickCount64;
        var now=Stopwatch.GetTimestamp();
        samples.Enqueue(now);
        transfer.Enqueue(milliseconds);
        while (samples.Count>1 && now-samples.Peek()>2*Stopwatch.Frequency)
        {
            samples.Dequeue();
            transfer.Dequeue();
        }
        if (lastPaint<nextReadout) return;
        nextReadout=lastPaint+400;
        GraphRange.Text=VideoLabel;
        GraphRange.ToolTip="Recorte da janela · "+accelerated.Resolution;
        LatencyLabel.Text="Cópia · ms";
        Latency.Text=transfer.Average().ToString("0.0");
        if(samples.Count>1 && now>samples.Peek())
            Fps.Text=((samples.Count-1)*(double)Stopwatch.Frequency/(now-samples.Peek())).ToString("0.0");
    }

    private async Task<AceSync.Core.Frame?> NativeFrame()
    {
        if (adapter==null || watch==null || selectedId==null || frameSize==null) return null;
        var size=frameSize;
        var ct=watch.Token;
        try
        {
            var shot=await adapter.Screenshot(selectedId,ct);
            if (!ct.IsCancellationRequested && !paused && shot.Version==size.Version && frameSize==size)
                return shot;
        }
        catch { /* No cached or cropped frame is substituted for a failed native capture. */ }
        Notify("Quadro indisponível. Confira a conexão.");
        return null;
    }
}
