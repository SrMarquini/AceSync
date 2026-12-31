using System.Windows.Media;
using System.ComponentModel;
using System.Diagnostics;
using System.IO;
using System.Runtime.InteropServices;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Media.Imaging;
using AceSync.Core;
using Microsoft.Win32;

namespace AceSync.Windows;

public partial class MainWindow
{
    private Mirract? adapter;
    private CancellationTokenSource? watch;
    private string? selectedId;
    private PhoneState? state;
    private FrameSize? frameSize;
    private AceSync.Core.Frame? lastFrame;
    private bool physical, paused, ownDialog, closing;
    private string problem = "";
    private long liveStart, lastPaint;
    private readonly List<string> journal = [];
    private readonly Queue<long> samples = new();
    private int frameMs;
    private bool cameraBusy;
    private bool? muted;
    private long mixerCheck;
    private Clip? clip;

    private void Journal(string note)
    {
        journal.Insert(0, $"{DateTime.Now:HH:mm:ss}  {note}");
        if (journal.Count > 80) journal.RemoveAt(journal.Count-1);
    }

    private void SwitchSource(bool real)
    {
        watch?.Cancel();
        watch?.Dispose();
        watch = null;
        ResetPicture();
        selectedId = null;
        state = null;
        muted = null;
        mixerCheck = 0;
        wide = paused = false;
        physical = real;
        session.Reset(Link.Live,Source.IPhone);
        if (real)
        {
            problem = "Procurando iPhone 16";
            watch = new CancellationTokenSource();
            Journal("Observação USB selecionada");
            _ = MonitorPhone(watch.Token);
        }
        Render();
    }

    private void ResetPicture()
    {
        StopFast();
        DropControl();
        if (clip != null) _ = FinishClip();
        lastFrame = null;
        frameSize = null;
        Feed.Source = null;
        pressed = null;
        samples.Clear();
        wide = false;
    }

    private void Missing(string reason)
    {
        if (frameSize != null) ResetPicture();
        if (problem != reason) Journal(reason);
        problem = reason;
        RenderLive();
    }

    private static BitmapSource Decode(byte[] png)
    {
        using var stream = new MemoryStream(png,false);
        var bitmap = BitmapFrame.Create(stream,BitmapCreateOptions.IgnoreColorProfile,BitmapCacheOption.OnLoad);
        bitmap.Freeze();
        return bitmap;
    }

    private async Task MonitorPhone(CancellationToken ct)
    {
        // One pending frame, no frame queue and no automatic input on reconnect.
        long nextStatus = 0;
        while (!ct.IsCancellationRequested)
        {
            try
            {
                if (paused || (WindowState == WindowState.Minimized && clip == null))
                {
                    if (frameSize != null) { ResetPicture(); problem = "Aguardando imagem"; RenderLive(); }
                    await Task.Delay(400,ct);
                    continue;
                }
                adapter ??= new Mirract();
                if (state == null || Environment.TickCount64 >= nextStatus || frameSize == null)
                {
                    var list = await adapter.List(ct);
                    ct.ThrowIfCancellationRequested();
                    singleCapture = list.Count(p => p.Capturing) == 1;
                    if (!singleCapture) StopFast();
                    var device = LiveRules.Select(list,selectedId);
                    if (device == null)
                    {
                        state = null;
                        Missing(list.Count(x => x.Online && x.Model == "iPhone17,3" && x.Connection == "usb") > 1
                            ? "Conecte só um iPhone 16" : "Aguardando iPhone 16");
                        await Task.Delay(1600,ct);
                        continue;
                    }
                    selectedId ??= device.Id;
                    var observedLease = manual;
                    var current = await adapter.Status(device.Id,ct);
                    ct.ThrowIfCancellationRequested();
                    if (paused) continue;
                    if (state?.Control.Acquired != current.Control.Acquired && manual == null && !taking && releasing.IsCompleted)
                        Journal(current.Control.Acquired ? "Controle externo detectado" : "Controle disponível");
                    state = current;
                    if (!state.Online || !state.Capturing || !state.Capabilities.Screenshot)
                    {
                        Missing(!state.Online ? "Reconectando" : "Inicie o espelhamento");
                        await Task.Delay(1200,ct);
                        continue;
                    }
                    if (frameSize != null && frameSize != state.Geometry) ResetPicture();
                    if (manual != null && observedLease == manual && (!state.Control.Acquired || state.Control.Transport != manualRoute))
                        DropControl();
                    if (Environment.TickCount64 >= mixerCheck)
                    {
                        muted = MirractAudio.Muted();
                        mixerCheck = Environment.TickCount64 + 5000;
                    }
                    nextStatus = Environment.TickCount64 + 1250;
                    RenderLive();
                }
                if (selectedId == null || state == null || paused) continue;
                if (DirectActive())
                {
                    await Task.Delay(70,ct);
                    continue;
                }
                var stamp = Environment.TickCount64;
                var shot = await adapter.Screenshot(selectedId,ct);
                var bmp = await Task.Run(() => Decode(shot.Bytes),ct);
                ct.ThrowIfCancellationRequested();
                if (paused || (WindowState == WindowState.Minimized && clip == null)) continue;
                if (shot.Version != state.Geometry.Version || state.Geometry.Width != bmp.PixelWidth ||
                    state.Geometry.Height != bmp.PixelHeight)
                {
                    Missing("Atualizando orientação");
                    nextStatus = 0;
                    await Task.Delay(150,ct);
                    continue;
                }
                bool first = frameSize == null;
                lastFrame = shot;
                frameSize = state.Geometry;
                lastPaint = Environment.TickCount64;
                if (first)
                {
                    problem = "";
                    liveStart = lastPaint;
                    Journal("Imagem USB recebida");
                    RenderLive();
                }
                Feed.Source = bmp;
                frameMs = (int)(lastPaint - stamp);
                samples.Enqueue(lastPaint);
                while (samples.Count > 1 && samples.Peek() < lastPaint-2000) samples.Dequeue();
                if (samples.Count >= 2 && lastPaint > samples.Peek())
                    Fps.Text = ((samples.Count-1)*1000.0/(lastPaint-samples.Peek())).ToString("0.0");
                Latency.Text = frameMs.ToString();
                if (clip != null && !clip.Offer(shot.Bytes)) _ = FinishClip();
                await Task.Delay((int)Math.Max(8,83-frameMs),ct);
            }
            catch (OperationCanceledException) when (ct.IsCancellationRequested) { break; }
            catch (Exception ex)
            {
                if (ct.IsCancellationRequested) break;
                state = null;
                Missing(ex is System.Net.Http.HttpRequestException {StatusCode: System.Net.HttpStatusCode.TooManyRequests}
                    ? "Limite de captura" : "Mirract indisponível");
                adapter?.Dispose();
                adapter = null;
                try { await Task.Delay(2200,ct); } catch (OperationCanceledException) { break; }
            }
        }
    }

    private void RenderLive()
    {
        if (!physical || closing) return;
        LayoutMode();
        bool live = frameSize != null;
        bool controlling = manual != null;
        bool occupied = state?.Control.Acquired == true && !controlling;
        Title = "AceSync  ·  iPhone 16";
        Badge.Text = "iPhone · USB";
        SwitchMode.Tag = Glyph("screen");
        SwitchMode.Content = "Simulação";
        IconLabel(Settings,"settings","Opções do iPhone");
        PhoneB.Visibility = Preview.Visibility = Graph.Visibility = BatteryIcon.Visibility = Visibility.Collapsed;
        PhoneAStatus.Text = state?.Online == true ? "Conectado" : "Aguardando";
        PhoneADot.Fill = StatusDot.Fill = ColorOf(live ? "Live" : "Muted");
        PhoneA.Background = ColorOf("Selected");
        Status.Text = paused ? "Prévia encerrada" : !live ? problem :
            clip != null ? "Gravando vídeo" : controlling ? "Controle manual" :
            occupied ? "Controle externo" : "Observação";
        if (clip != null && controlling) Status.Text = "Gravando · Manual";
        if (clip != null && occupied) Status.Text = "Gravando · Externo";
        if (clip != null) StatusDot.Fill = ColorOf("Stop");
        End.Content = paused ? "Reconectar" : "Encerrar";
        End.Tag = paused ? null : Glyph("stop");
        Empty.Visibility = ShowIf(!live);
        Feed.Visibility = Dock.Visibility = Transport.Visibility = Expand.Visibility = ShowIf(live);
        Feed.Cursor = controlling ? System.Windows.Input.Cursors.Hand : System.Windows.Input.Cursors.Arrow;
        EmptyTitle.Text = Status.Text;
        Explanation.Text = paused ? "A sessão do Mirract permanece independente." :
            "Conecte o iPhone 16 pelo cabo e inicie a transmissão no Mirract com a API local ativa.";
        Choose.Content = paused ? "Reconectar" : "Abrir Mirract";
        DeviceName.Text = "iPhone 16";
        Platform.Text = "iOS · " + PhoneAStatus.Text;
        Mini.Visibility = Visibility.Collapsed;
        VideoIcon.Visibility = ShowIf(live);
        VideoValue.Text = live ? "USB-C" : "—";
        var route = state?.Control.Transport;
        InputIcon.Visibility = ShowIf(route is "WirelessDirect" or "WiredDirect");
        InputIcon.Data = Glyph(route == "WirelessDirect" ? "wifi" : "usb");
        InputValue.Text = route switch { "WirelessDirect" => "Wi-Fi", "WiredDirect" => "USB-C", _ => route ?? "—" };
        ResolutionValue.ToolTip = "Resolução da fonte USB. O modo GPU usa a resolução da janela do Mirract.";
        ResolutionValue.Text = live ? $"{frameSize!.Width} × {frameSize.Height}" : "—";
        BatteryValue.Text = "—";
        GraphRange.Text = accelerated == null ? "PNG" : VideoLabel;
        LatencyLabel.Text = accelerated == null ? "PNG · ms" : "Cópia · ms";
        if (!live) Fps.Text = Latency.Text = "—";
        Audio.Text = live ? muted switch { true => "Mudo", false => "Ativo", _ => "Mirract" } : "—";
        Audio.FontSize = 15;
        Observe.IsEnabled = live;
        Manual.IsEnabled = live && !occupied && state?.Control.Available == true && !taking;
        Observe.Background = !controlling && live ? ColorOf("Selected") : Brushes.Transparent;
        Manual.Background = controlling ? ColorOf("Selected") : Brushes.Transparent;
        Hint.Text = controlling ? "Clique na tela para digitar. F9 libera o controle." :
            !live ? "Aguardando imagem do Mirract." : occupied ? "Outro cliente está no controle. Aguarde a liberação." :
            !Manual.IsEnabled ? "Ative o controle no Mirract para usar o mouse." : "Somente leitura. Selecione Manual para enviar comandos.";
        Agent.Visibility = Visibility.Collapsed;
        SendText.Visibility = ShowIf(controlling && state?.Capabilities.TextInput == true);
        IconLabel(Sound,muted == true ? "mute" : "volume",muted switch {
            true => "Reativar áudio do Mirract", false => "Silenciar áudio do Mirract", _ => "Abrir Mirract para ajustar o áudio" });
        IconLabel(Rotate,"rotate","Orientação automática · gire o iPhone");
        IconLabel(Shot,"camera","Salvar captura PNG");
        IconLabel(Record,clip == null ? "record" : "stop",clip == null ? "Gravar prévia sem som" : "Parar e salvar vídeo");
        Record.Foreground = ColorOf("Stop");
        Record.Background = clip == null ? Brushes.Transparent : ColorOf("Selected");
        Record.IsEnabled = !cameraBusy && File.Exists(Path.Combine(Mirract.ProgramFolder,"tools","ffmpeg","ffmpeg.exe"));
        if (!Record.IsEnabled) Record.ToolTip = "Gravação indisponível";
    }

    [DllImport("user32.dll")] private static extern bool SetForegroundWindow(IntPtr hwnd);
    [DllImport("user32.dll")] private static extern bool ShowWindowAsync(IntPtr hwnd,int command);

    private void OpenBridge()
    {
        try
        {
            var path = Path.Combine(Mirract.ProgramFolder,"iPhoneMirror.exe");
            using var process = Process.GetProcessesByName("iPhoneMirror")
                .FirstOrDefault(p => string.Equals(p.MainModule?.FileName,path,StringComparison.OrdinalIgnoreCase));
            if (process == null) Process.Start(new ProcessStartInfo(path) {WorkingDirectory=Mirract.ProgramFolder,UseShellExecute=false});
            else if (process.MainWindowHandle != IntPtr.Zero)
            {
                ShowWindowAsync(process.MainWindowHandle,9);
                SetForegroundWindow(process.MainWindowHandle);
            }
            else Notify("Abra o Mirract pela bandeja do Windows.");
        }
        catch { Notify("Não foi possível abrir o Mirract."); }
    }

    private async void LiveAction(Button b)
    {
        switch (b.Name)
        {
            case "Help":
                Ask("iPhone por USB", "O Mirract fornece a imagem e reproduz o som. Em observação, a prévia usa a área visível da janela do Mirract. Mantenha-a aberta e não minimizada. Cópia · ms mede a transferência local, não o atraso total. Controle manual e gravação usam PNG. Para gravar com áudio, use o Mirract.\n\nManual reserva o controle. Clique na imagem para focar, arraste para deslizar e use a roda para rolar. F9 libera o controle. F11 amplia. Encerrar fecha só a prévia.");
                break;
            case "Devices": case "Add": case "PhoneA": case "Options": case "Settings":
                var option = Ask("iPhone 16 por USB","A reconexão não concede controle. O simulador funciona sem aparelho.",
                    preferFast ? "Usar apenas PNG" : "Ativar prévia direta", "Sincronismo de áudio", "Abrir Mirract","Agentes de IA","Atividade","Simulação");
                if (option is "Usar apenas PNG" or "Ativar prévia direta")
                {
                    preferFast = option == "Ativar prévia direta";
                    if (!preferFast) StopFast();
                    retryAfter = 0;
                    Notify(preferFast ? "Prévia direta preferida" : "Modo PNG");
                }
                if (option == "Sincronismo de áudio") ChooseDelay();
                if (option == "Simulação") SwitchSource(false);
                if (option == "Abrir Mirract") OpenBridge();
                if (option == "Agentes de IA") AgentInfo();
                if (option == "Atividade") Ask("Atividade",string.Join("\n\n",journal));
                break;
            case "History": Ask("Atividade",string.Join("\n\n",journal)); break;
            case "Agents": AgentInfo(); break;
            case "Choose": if (!paused) { OpenBridge(); break; } goto case "End";
            case "End":
                paused = !paused;
                Journal(paused ? "Prévia encerrada" : "Reconexão solicitada");
                state = null;
                ResetPicture();
                problem = "Reconectando";
                RenderLive();
                break;
            case "Observe": case "Reclaim": DropControl(); break;
            case "Manual": await TakeControl(); break;
            case "Expand": wide = !wide; LayoutMode(); break;
            case "Sound":
                if (muted == null) { OpenBridge(); break; }
                muted = MirractAudio.Muted(toggle:true);
                RenderLive();
                Notify(muted switch { true => "Mirract silenciado", false => "Áudio do Mirract ativo", _ => "Saída indisponível" });
                break;
            case "Rotate": Notify("Gire o iPhone. A orientação acompanha a captura."); break;
            case "Shot": await SaveFrame(); break;
            case "Record": if (clip != null) await FinishClip(); else StartClip(); break;
            case "SendText": PasteDialog(); break;
            case "Studio": Feed.Focus(); break;
        }
    }

    private async Task SaveFrame()
    {
        var frame = await NativeFrame();
        if (frame == null) return;
        var save = new SaveFileDialog {FileName=$"AceSync-{DateTime.Now:yyyyMMdd-HHmmss}.png",Filter="PNG|*.png"};
        if (save.ShowDialog(this) != true) return;
        try { File.WriteAllBytes(save.FileName,frame.Bytes); Notify("Captura salva"); Journal("PNG salvo"); }
        catch { Notify("Falha ao salvar captura."); }
    }

    private void AgentInfo()
    {
        string status = manual != null ? "Use Observar para liberar o aparelho." :
            state?.Control.Acquired == true ? "Controle externo. Interrompa em Reclaim device control no Mirract." :
            "O cliente MCP solicita o controle ao Mirract. A API não informa o nome do agente.";
        var choices = Directory.Exists(CodexSetup.Skill) ? new[] {"Abrir Mirract"} :
            new[] {"Configurar skill do AceSync", "Abrir Mirract"};
        var answer = Ask("Agentes de IA",status+"\n\n"+CodexSetup.Summary(), choices);
        if (answer == "Abrir Mirract") OpenBridge();
        if (answer != "Configurar skill do AceSync") return;
        if (Ask("Instalar skill no Codex?", "Criar SKILL.md e agents/openai.yaml em "+CodexSetup.Skill+
            ". A skill orienta o uso do MCP mirract existente. Não modifica o servidor, as permissões ou outras skills. Para desfazer, remova apenas essa nova pasta.", "Instalar skill") == null) return;
        try { CodexSetup.Install(CodexSetup.Skill); Ask("Skill instalada","Abra uma nova sessão do Codex e use $acesync."); }
        catch { Ask("Instalação não concluída","Confira a pasta de destino. Uma skill existente não será substituída."); }
    }

    private async void FinishWindow(object? sender, CancelEventArgs e)
    {
        if (closing) return;
        if (!physical && releasing.IsCompleted && finishing.IsCompleted) { adapter?.Dispose(); return; }
        e.Cancel = true;
        if (!IsEnabled) return;
        IsEnabled = false;
        StopFast();
        tick.Stop();
        watch?.Cancel();
        await ReleaseManual();
        await FinishClip();
        adapter?.Dispose();
        closing = true;
        _ = Dispatcher.BeginInvoke(Close);
    }
}
