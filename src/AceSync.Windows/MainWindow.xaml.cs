using System.Runtime.InteropServices;
using System.Windows;
using System.Windows.Automation;
using System.Windows.Controls;
using System.Windows.Input;
using System.Windows.Interop;
using System.Windows.Media;
using System.Windows.Threading;
using AceSync.Core;

namespace AceSync.Windows;

public partial class MainWindow : Window
{
    private readonly Session session = new(() => Environment.TickCount64);
    private readonly DispatcherTimer tick = new() { Interval = TimeSpan.FromMilliseconds(250) };
    private long hideAfter;
    private bool wide;
    private bool compact;

    public MainWindow() : this(Mirract.Installed) { }

    public MainWindow(bool usePhone)
    {
        InitializeComponent();
        Width = Math.Min(Width, SystemParameters.WorkArea.Width);
        Height = Math.Min(Height, SystemParameters.WorkArea.Height);
        SourceInitialized += (_, _) => DarkCaption(this);
        tick.Tick += (_, _) => RefreshTime();
        Loaded += (_, _) => { LayoutMode(); Render(); tick.Start(); if (usePhone) SwitchSource(true); };
        Deactivated += (_, _) => { if (physical && !ownDialog) DropControl(); };
        Closing += FinishWindow;
        Closed += (_, _) => { tick.Stop(); session.Reset(Link.Closed); };
        Render();
    }

    [DllImport("dwmapi.dll")]
    private static extern int DwmSetWindowAttribute(IntPtr hwnd, int attribute, ref int value, int size);

    private static void DarkCaption(Window window)
    {
        int enabled = 1;
        DwmSetWindowAttribute(new WindowInteropHelper(window).Handle, 20, ref enabled, sizeof(int));
    }

    private static Visibility ShowIf(bool yes) => yes ? Visibility.Visible : Visibility.Collapsed;
    private Brush ColorOf(string key) => (Brush)FindResource(key);
    private Geometry Glyph(string key) => (Geometry)FindResource("i" + key);

    private void Notify(string message)
    {
        Toast.Visibility = Visibility.Visible;
        Message.Text = message;
        hideAfter = Environment.TickCount64 + 2100;
    }

    private void RefreshTime()
    {
        if (physical)
        {
            RenewIfNeeded();
            if (Environment.TickCount64 >= hideAfter) Toast.Visibility = Visibility.Collapsed;
            Duration.Text = frameSize == null ? "" : TimeSpan.FromMilliseconds(Environment.TickCount64 - liveStart).ToString(@"hh\:mm\:ss");
            return;
        }
        if (session.Expire())
        {
            Render();
            Notify("Tempo esgotado · Apenas observação");
        }
        if (Environment.TickCount64 >= hideAfter) Toast.Visibility = Visibility.Collapsed;
        Duration.Text = session.Live ? session.Elapsed.ToString(@"hh\:mm\:ss") : "";
        if (session.Mode == Access.Agent)
        {
            Hint.Text = $"Codex · Mirract Lab · {session.Remaining} s restantes";
            Reclaim.Content = $"Retomar · {session.Remaining} s";
        }
    }

    private void ResizePanels(object sender, SizeChangedEventArgs e)
    {
        if (IsLoaded) LayoutMode();
    }

    private void LayoutMode()
    {
        compact = (Root.ActualWidth > 0 ? Root.ActualWidth : Width) < 1080;
        bool shortWindow = Root.ActualHeight < 720;
        Identity.Margin = shortWindow ? new Thickness(0,4,0,6) : new Thickness(0,16,0,18);
        Mini.Height = shortWindow ? 44 : 64;
        Mini.Width = shortWindow ? 22 : 33;
        ControlDivider.Margin = new Thickness(0, shortWindow ? 8 : 20, 0, shortWindow ? 8 : 20);
        Sidebar.Visibility = ShowIf(!wide && !compact);
        Inspector.Visibility = ShowIf(!wide);
        Inspector.Width = compact ? 266 : 300;
        Center.Margin = new Thickness(compact ? 14 : 28, 16, compact ? 14 : 28, 20);
        TitleText.FontSize = compact ? 21 : 28;
        if (physical) Reclaim.Content = "Liberar · F9";
        Reclaim.Visibility = ShowIf(wide && (physical ? manual != null : session.Mode == Access.Agent));
        IconLabel(Expand,wide ? "close" : "expand",wide ? "Restaurar prévia (Esc)" : "Ampliar prévia (F11)");
        TitleText.Text = wide ? (physical ? "iPhone 16" : session.Device.Name) : "Espelhamento";
    }

    private void IconLabel(Button b, string icon, string label)
    {
        b.Tag = Glyph(icon);
        b.ToolTip = label;
        AutomationProperties.SetName(b,label);
    }

    private void DeviceButton(Button button, TextBlock status, System.Windows.Shapes.Ellipse dot, Source source)
    {
        bool selected = session.Source == source && session.State != Link.NoDevice;
        bool live = selected && session.Live;
        button.Background = selected ? ColorOf("Selected") : Brushes.Transparent;
        status.Text = live ? "Conectado" : "Desconectado";
        dot.Fill = ColorOf(live ? "Live" : "Muted");
        AutomationProperties.SetItemStatus(button,status.Text);
    }

    private void Render()
    {
        if (physical) { RenderLive(); return; }
        Title = "AceSync  ·  Simulação";
        Audio.FontSize = 19;
        Record.IsEnabled = true;
        Badge.Text = "Simulação";
        SwitchMode.Tag = Glyph("phone");
        SwitchMode.Content = "iPhone por USB";
        PhoneB.Visibility = Visibility.Visible;
        Feed.Visibility = SendText.Visibility = Visibility.Collapsed;
        GraphRange.Text = "30 s";
        LatencyLabel.Text = "Latência";
        Choose.Content = "Escolher dispositivo";
        IconLabel(Rotate, "rotate", "Girar tela");
        IconLabel(Shot, "camera", "Simular captura");
        IconLabel(Settings, "settings", "Cenários de teste");
        bool live = session.Live;
        if (!live) wide = false;
        LayoutMode();
        DeviceButton(PhoneA,PhoneAStatus,PhoneADot,Source.IPhone);
        DeviceButton(PhoneB,PhoneBStatus,PhoneBDot,Source.Pixel);
        var d = session.Device;
        bool ios = session.Source == Source.IPhone;
        bool absent = session.State == Link.NoDevice;
        bool agent = session.Mode == Access.Agent;
        StatusDot.Fill = ColorOf(session.Recording ? "Stop" : live ? "Live" : "Muted");
        Status.Text = session.State switch
        {
            Link.Closed => "Sessão encerrada", Link.Lost => "Conexão perdida",
            Link.NoDevice => "Sem dispositivo", Link.MissingEngine => "Motor indisponível",
            _ => (session.Recording ? "Gravando · " : "") + (agent ? "Codex no controle" :
                session.Mode == Access.Manual ? "Controle manual" : "Ao vivo")
        };
        End.Content = live ? "Encerrar" : absent ? "Escolher" : "Reconectar";
        End.Tag = live ? Glyph("stop") : null;
        EmptyTitle.Text = Status.Text;
        Explanation.Text = session.State switch
        {
            Link.MissingEngine => "O adaptador não respondeu. Reconecte para simular a recuperação.",
            Link.Lost => "A autorização terminou. Reconecte para iniciar em observação.",
            _ => "Escolha uma fonte para iniciar outra sessão simulada."
        };
        Empty.Visibility = ShowIf(!live);
        Preview.Visibility = Dock.Visibility = Transport.Visibility = Graph.Visibility =
            VideoIcon.Visibility = BatteryIcon.Visibility = InputIcon.Visibility = Expand.Visibility = ShowIf(live);
        Phone.LayoutTransform = session.Landscape ? new RotateTransform(90) : Transform.Identity;
        Notch.Width = ios ? 72 : 12;
        Notch.Height = ios ? 21 : 12;
        DeviceName.Text = absent ? "Nenhum aparelho" : d.Name;
        Platform.Text = absent ? "Selecione uma fonte" : d.SystemName + (live ? " · Conectado" : " · Desconectado");
        Mini.Visibility = ShowIf(!absent);
        VideoValue.Text = live ? "USB-C" : "—";
        InputValue.Text = live ? d.Input : "—";
        InputIcon.Data = Glyph(ios ? "wifi" : "usb");
        BatteryValue.Text = live ? d.Battery + "%" : "—";
        ResolutionValue.Text = live ? session.Resolution : "—";
        Observe.IsEnabled = Manual.IsEnabled = Agent.IsEnabled = live;
        Observe.Background = live && session.Mode == Access.Observe ? ColorOf("Selected") : Brushes.Transparent;
        Manual.Background = session.Mode == Access.Manual ? ColorOf("Selected") : Brushes.Transparent;
        Hint.Text = !live ? "Conecte uma fonte para liberar o controle." : session.Mode == Access.Manual ?
            "Mouse e teclado simulados. Nenhum comando sai do estúdio." :
            "Apenas visualização. Nenhum comando será enviado.";
        Agent.Visibility = ShowIf(agent);
        Agent.Tag = Glyph("pointer");
        Agent.Content = "Retomar controle";
        Fps.Text = live ? "60" : "—";
        Latency.Text = live ? "2,6 ms" : "—";
        Audio.Text = live ? session.Audio ? "48 kHz" : "Mudo" : "—";
        IconLabel(Sound, session.Audio ? "volume" : "mute", session.Audio ? "Silenciar" : "Ativar áudio");
        IconLabel(Record, session.Recording ? "stop" : "record", session.Recording ? "Parar gravação" : "Simular gravação");
        Record.Foreground = ColorOf("Stop");
        Record.Background = session.Recording ? ColorOf("Selected") : Brushes.Transparent;
        RefreshTime();
    }

    private void OnKey(object sender, KeyEventArgs e)
    {
        if (physical) { PhoneKey(e); return; }
        if (e.IsRepeat) return;
        if ((e.Key == Key.F11 && session.Live) || (e.Key == Key.Escape && wide))
        {
            wide = !wide;
            LayoutMode();
            Expand.Focus();
            e.Handled = true;
        }
        else if (e.Key == Key.F9 && session.Mode == Access.Agent)
        {
            session.SetManual(true);
            Render();
            Notify("Controle retomado");
            e.Handled = true;
        }
        else if (e.Key == Key.D && Keyboard.Modifiers == ModifierKeys.Control)
        {
            SelectDevice();
            Render();
            e.Handled = true;
        }
    }

    private string? Ask(string title, string description, params string[] choices)
    {
        var panel = new StackPanel { Margin = new Thickness(24) };
        var dialog = new Window
        {
            Owner = this, Title = title, Width = 420, SizeToContent = SizeToContent.Height,
            MaxHeight = Math.Min(620, SystemParameters.WorkArea.Height - 30),
            WindowStartupLocation = WindowStartupLocation.CenterOwner,
            ResizeMode = ResizeMode.NoResize, ShowInTaskbar = false,
            Style = (Style)FindResource("Shell"),
            Content = new ScrollViewer { Content = panel, VerticalScrollBarVisibility = ScrollBarVisibility.Auto }
        };
        dialog.SourceInitialized += (_, _) => DarkCaption(dialog);
        panel.Children.Add(new TextBlock { Text = title, FontSize = 22, FontWeight = FontWeights.SemiBold });
        panel.Children.Add(new TextBlock { Text = description, TextWrapping = TextWrapping.Wrap, Foreground = ColorOf("Muted"), Margin = new Thickness(0,10,0,14) });
        string? answer = null;
        foreach (var option in choices)
        {
            var button = new Button { Content = option, Background = ColorOf("Selected"), Margin = new Thickness(0,3,0,3) };
            button.Click += (_, _) => { answer = option; dialog.Close(); };
            panel.Children.Add(button);
        }
        panel.Children.Add(new Button { Content = choices.Length > 0 ? "Cancelar" : "Fechar", IsCancel = true, Margin = new Thickness(0,10,0,0) });
        dialog.ShowDialog();
        return answer;
    }

    private void SelectDevice()
    {
        switch (Ask("Dispositivos", "A troca encerra a sessão anterior. As fontes são fictícias.", "iPhone 16", "Pixel 9", "Simular perda de conexão"))
        {
            case "iPhone 16": Select(Source.IPhone); break;
            case "Pixel 9": Select(Source.Pixel); break;
            case "Simular perda de conexão": session.Reset(Link.Lost); break;
        }
    }

    private void Select(Source source)
    {
        if (!session.Live || session.Source != source) session.Reset(Link.Live, source);
    }

    private void Control()
    {
        if (!session.Live) { SelectDevice(); return; }
        if (session.Mode == Access.Agent) { session.SetManual(true); return; }
        long revision = session.Revision;
        if (Ask("Agentes de IA", $"Simular por 60 segundos a leitura, toques e teclado no Mirract Lab do {session.Device.Name}. F9 retoma o controle enquanto a janela estiver ativa. Nenhum agente real será iniciado.", "Simular por 60 s") != null)
            session.Authorize(revision);
    }

    private void Scenarios()
    {
        switch (Ask("Opções de sessão", "Simule estados sem alterar o Windows ou o celular.", "Dispositivos", "Agentes de IA", "Atividade", "Conexão perdida", "Motor indisponível", "Sem dispositivo", "Reiniciar demonstração"))
        {
            case "Dispositivos": SelectDevice(); break;
            case "Agentes de IA": Control(); break;
            case "Atividade": HistoryDialog(); break;
            case "Conexão perdida": session.Reset(Link.Lost); break;
            case "Motor indisponível": session.Reset(Link.MissingEngine); break;
            case "Sem dispositivo": session.Reset(Link.NoDevice); break;
            case "Reiniciar demonstração": session.Reset(Link.Live,Source.IPhone); break;
        }
    }

    private void HistoryDialog() => Ask("Atividade", string.Join("\n\n",session.Events));

    private void Action(object sender, RoutedEventArgs e)
    {
        var button = (Button)sender;
        Toast.Visibility = Visibility.Collapsed;
        if (button == SwitchMode)
        {
            if (physical && clip != null && Ask("Finalizar vídeo?", "A gravação da prévia será encerrada antes da troca.", "Finalizar e trocar") == null) return;
            SwitchSource(!physical);
            return;
        }
        if (physical) { LiveAction(button); return; }
        switch (button.Name)
        {
            case "Settings": case "Options": Scenarios(); break;
            case "Devices": case "Add": case "Choose": SelectDevice(); break;
            case "History": HistoryDialog(); break;
            case "PhoneA": Select(Source.IPhone); break;
            case "PhoneB": Select(Source.Pixel); break;
            case "Studio": if (session.Live) Expand.Focus(); else Choose.Focus(); break;
            case "End":
                if (session.State == Link.NoDevice) SelectDevice();
                else session.Reset(session.Live ? Link.Closed : Link.Live);
                break;
            case "Manual": case "Reclaim": session.SetManual(true); break;
            case "Observe": session.SetManual(false); break;
            case "Agent": session.SetManual(true); break;
            case "Agents": Control(); break;
            case "Rotate": session.Rotate(); break;
            case "Sound": session.ToggleAudio(); break;
            case "Record": session.ToggleRecording(); break;
            case "Shot": session.Capture(); break;
            case "Expand": wide = !wide; break;
            case "Help": Ask("AceSync · Estúdio", "Simulador local. Nenhuma imagem, gravação ou comando sai deste aplicativo.\n\nCtrl+D · Dispositivos\nF11 · Ampliar prévia\nEsc · Restaurar\nF9 · Retomar controle\n\nEm janelas compactas, use Ajustes para abrir Dispositivos, Agentes de IA e Atividade."); return;
        }
        Render();
        if (button == Sound || button == Shot || button == Record || button == Rotate || button == Reclaim)
            Notify(session.Events[0]);
    }
}
