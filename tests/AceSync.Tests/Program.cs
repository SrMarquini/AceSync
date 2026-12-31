using AceSync.Core;
using AceSync.Windows;
using System.IO;
using System.Windows.Threading;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Media;
using System.Windows.Media.Imaging;

internal static class Program
{
    private static int passed;
    private static void Check(bool ok, string label)
    {
        if (!ok) throw new InvalidOperationException(label);
        Console.WriteLine($"OK {++passed} · {label}");
    }

    [STAThread]
    private static void Main(string[] args)
    {
        if (args is ["--preview-probe",var count,var delay]) { PreviewProbe.Run(Math.Clamp(int.Parse(count),3,60),int.Parse(delay)); return; }
        if (args is ["--preview-probe",var duration]) { PreviewProbe.Run(Math.Clamp(int.Parse(duration),3,60)); return; }
        if (args is ["--check-mirract"])
        {
            using var bridge = new Mirract();
            var source = LiveRules.Select(bridge.List(default).GetAwaiter().GetResult(),null);
            Check(source != null, "iPhone 16 USB");
            Console.WriteLine($"Audio mixer detected={MirractAudio.Muted().HasValue}");
            var state = bridge.Status(source!.Id,default).GetAwaiter().GetResult();
            Console.WriteLine($"Online={state.Online} Capturing={state.Capturing} Available={state.Control.Available} Acquired={state.Control.Acquired}");
            return;
        }
        if (args is ["--check-clip",var destination])
        {
            var sample = File.ReadAllBytes(Path.Combine(Directory.GetCurrentDirectory(),"design","studio.png"));
            var recording = new Clip(destination);
            for (int i = 0; i < 20; i++)
            {
                recording.Offer(sample);
                Thread.Sleep(100);
            }
            Check(recording.Finish().WaitAsync(TimeSpan.FromSeconds(12)).GetAwaiter().GetResult(),"Gravação sintética");
            return;
        }
        CheckDelay();
        CheckLive();
        long now = 0;
        var s = new Session(() => now);
        Check(s.Live && s.Mode == Access.Observe, "Observação");
        Check(s.Authorize(0) && !s.Authorize(0), "Reserva exclusiva");
        now = 59999;
        Check(s.Mode == Access.Agent && s.Remaining == 1, "Último segundo");
        now++;
        Check(s.Mode == Access.Observe && s.Expire() && !s.Expire(), "Expiração sem depender do timer");
        s.Authorize(0);
        s.SetManual(true);
        Check(s.Mode == Access.Manual && s.Remaining == 0, "Retomada");
        s.Authorize(0);
        s.Rotate();
        Check(s.Mode == Access.Observe && !s.Authorize(0), "Rotação invalida autorização anterior");
        s.ToggleRecording();
        s.Reset(Link.Lost);
        s.ToggleRecording();
        Check(!s.Recording && !s.Authorize(s.Revision), "Queda bloqueia comandos");
        s.Reset(Link.Live,Source.Pixel);
        Check(s.Resolution == "1080 × 2424" && !s.Landscape && s.Audio, "Troca limpa o estado");
        for (int i=0; i<110; i++) s.Capture();
        Check(s.Events.Count == 100, "Histórico limitado");

        var app = new App();
        app.InitializeComponent();
        var window = new MainWindow(false);
        // Exercise a real, non-activating WPF window without using any connected device.
        window.Opacity = 0;
        window.ShowActivated = false;
        window.ShowInTaskbar = false;
        window.Show();
        var root = (Grid)window.Content;

        T Item<T>(string name) where T:FrameworkElement =>
            (T)LogicalTreeHelper.FindLogicalNode(root,name);
        void Click(string name) => Item<Button>(name).RaiseEvent(new RoutedEventArgs(Button.ClickEvent));
        void Frame(int width,int height,string name)
        {
            // The hosted runner can cap the monitor width below our desktop breakpoint.
            root.Width = width;
            root.Height = height;
            window.UpdateLayout();
            window.Dispatcher.Invoke(() => {}, DispatcherPriority.ApplicationIdle);
            var size = new Size(width,height);
            root.Measure(size);
            root.Arrange(new Rect(size));
            root.UpdateLayout();
            Check(Math.Abs(root.ActualWidth - width) <= 1 && Math.Abs(root.ActualHeight - height) <= 1, name);
            Check(Item<Viewbox>("Preview").ActualWidth > 0 || !Item<Button>("Agent").IsEnabled, "Área de prévia");
            if (args.Length != 1) return;
            var bitmap = new RenderTargetBitmap(width,height,96,96,PixelFormats.Pbgra32);
            bitmap.Render(root);
            var encoder = new PngBitmapEncoder();
            encoder.Frames.Add(BitmapFrame.Create(bitmap));
            using var file = File.Create(Path.Combine(args[0],name+".png"));
            encoder.Save(file);
        }
        void Choose(string button, string option)
        {
            window.Dispatcher.BeginInvoke(DispatcherPriority.ApplicationIdle, () =>
            {
                var dialog = window.OwnedWindows.OfType<Window>().Single();
                var panel = (StackPanel)((ScrollViewer)dialog.Content).Content;
                panel.Children.OfType<Button>().Single(b => b.Content.ToString() == option)
                    .RaiseEvent(new RoutedEventArgs(Button.ClickEvent));
            });
            Click(button);
        }
        Frame(1400,850,"Estudio");
        Check(Item<Border>("Sidebar").Visibility == Visibility.Visible, "Menu completo");
        Check(Item<Button>("Agent").Visibility == Visibility.Collapsed, "Sem ação de IA em repouso");
        Choose("Agents","Simular por 60 s");
        Check(Item<Button>("Agent").Visibility == Visibility.Visible, "Retomada disponível");
        Click("Expand");
        Check(Item<Button>("Reclaim").Visibility == Visibility.Visible, "Retomada ampliada");
        Click("Reclaim");
        Click("Expand");
        Check(Item<TextBlock>("Status").Text == "Controle manual", "Retomada na janela");
        Choose("Settings","Motor indisponível");
        Check(!Item<Button>("Manual").IsEnabled, "Motor ausente");
        Choose("Options","Sem dispositivo");
        Check(Item<TextBlock>("DeviceName").Text == "Nenhum aparelho","Sem dispositivo");
        Choose("End","iPhone 16");
        Click("PhoneB");
        Check(Item<TextBlock>("DeviceName").Text=="Pixel 9", "Pixel");
        Click("Rotate");
        Check(Item<TextBlock>("ResolutionValue").Text=="2424 × 1080", "Paisagem");
        Click("Manual");
        Click("Sound");
        Click("Record");
        Check(Item<TextBlock>("Audio").Text=="Mudo" && Item<TextBlock>("Status").Text.Contains("Gravando"), "Áudio e gravação");
        Frame(1220,740,"Paisagem");
        Click("Expand");
        Check(Item<Border>("Inspector").Visibility==Visibility.Collapsed,"Prévia");
        Click("Expand");
        Click("End");
        Check(!Item<Button>("Agent").IsEnabled && Item<StackPanel>("Empty").Visibility==Visibility.Visible,"Fim da sessão");
        Frame(1100,650,"Encerrada");
        Click("End");
        Check(Item<Button>("Agent").IsEnabled,"Reconexão");
        Frame(830,550,"Compacta");
        Check(Item<Border>("Sidebar").Visibility == Visibility.Collapsed,"Modo compacto");
        Check(Item<Button>("Agent").Visibility == Visibility.Collapsed, "Reconexão sem autorização");
        window.Close();
        app.Shutdown();
    }
    private static void CheckDelay()
    {
        var queue=new VideoDelay(50);
        byte[] sample=[1,2,3];
        Check(queue.QueueFrame(sample,0),"Quadro aceito");
        sample[0]=2;
        int result=0;
        queue.PresentDue(49,b=>result=b[0]);
        Check(result==0,"Sem apresentação adiantada");
        queue.PresentDue(50,b=>result=b[0]);
        Check(result==1,"Cópia independente");
        queue.QueueFrame(sample,55);
        sample[0]=3;
        queue.QueueFrame(sample,60);
        int calls=0;
        queue.PresentDue(110,b=>{calls++;result=b[0];});
        Check(calls==1 && result==3 && queue.Count==0,"Descartar quadros atrasados");
        for(int i=0;i<100;i++) queue.QueueFrame(sample,120);
        Check(queue.Count==20,"Fila limitada");
        Check(!new VideoDelay(0).QueueFrame(sample,0),"Sem fila por padrão");
    }

    private static void CheckLive()
    {
        var frame = new FrameSize(1179,2556,"sample");
        var flags = new Capabilities(true,true,true,true,true);
        var phone = new PhoneInfo("test","iPhone17,3","usb",true,true,true,"WirelessDirect",flags,frame);
        var state = new PhoneState(true,true,new Ownership(true,true,"WirelessDirect"),frame,flags);
        Check(LiveRules.Select([phone],null)==phone,"Um aparelho compatível");
        Check(LiveRules.Select([phone,phone with { Id="other" }],null)==null,"Seleção ambígua");
        Check(LiveRules.Select([phone],"previous")==null,"Sem troca implícita");
        Check(LiveRules.Select([phone with { Connection="airplay" }],null)==null,"Não substituir USB por AirPlay");
        Check(LiveRules.CanSend(state,frame,"WirelessDirect",true),"Controle híbrido");
        Check(!LiveRules.CanSend(state,frame,"WiredDirect",true),"Troca de transporte");
        Check(!LiveRules.CanSend(state,frame,"WirelessDirect",false),"Janela sem foco");
        Check(!LiveRules.CanSend(state,frame with {Version="old"},"WirelessDirect",true),"Geometria antiga");
        Check(!LiveRules.CanSend(state with {Capturing=false},frame,"WirelessDirect",true),"Captura parada");
        Check(!LiveRules.CanSend(state with {Control=state.Control with {Acquired=false}},frame,"WirelessDirect",true),"Reserva ausente");
        Check(LiveRules.Map(400,300,800,600,frame)==new Pixel(589,1278),"Centro em retrato");
        Check(LiveRules.Map(0,300,800,600,frame)==null,"Rejeitar faixa lateral");
        Check(LiveRules.Map(400,0,800,600,new FrameSize(2556,1179,"2"))==null,"Rejeitar faixa superior");
        Check(LiveRules.Map(double.NaN,5,800,600,frame)==null,"Coordenada inválida");
        var tmp=Directory.CreateTempSubdirectory("ace-test-");
        try
        {
            var target = Path.Combine(tmp.FullName,"acesync");
            CodexSetup.Install(target);
            var file = Path.Combine(target,"SKILL.md");
            Check(File.ReadAllText(file).Contains("name: acesync"),"Skill incorporada");
            File.AppendAllText(file,"local");
            try { CodexSetup.Install(target); throw new Exception("Sobrescrita indevida"); }
            catch (IOException) { Check(File.ReadAllText(file).EndsWith("local"),"Skill existente preservada"); }
        }
        finally { tmp.Delete(true); }
    }
}
