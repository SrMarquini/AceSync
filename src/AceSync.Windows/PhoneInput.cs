using System.Windows;
using System.Windows.Controls;
using System.Windows.Input;
using AceSync.Core;

namespace AceSync.Windows;

public partial class MainWindow
{
    private Reservation? manual;
    private string? manualRoute;
    private bool taking;
    private Window? textWindow;
    private int generation;
    private (Pixel Point,long Time)? pressed;
    private readonly SemaphoreSlim serial = new(1,1);
    private Task releasing = Task.CompletedTask;
    private long renewed;

    private async Task TakeControl()
    {
        if (manual != null) { Feed.Focus(); return; }
        if (taking || adapter == null || selectedId == null || frameSize == null || state == null || watch == null) return;
        var bridge = adapter;
        var id = selectedId;
        var requested = frameSize;
        var route = state.Control.Transport;
        int epoch = generation;
        var ct = watch.Token;
        taking = true;
        StopFast();
        RenderLive();
        try
        {
            await releasing;
            if (epoch != generation || !IsActive) return;
            var lease = await bridge.Acquire(id,null,ct);
            if (epoch != generation || ct.IsCancellationRequested || !IsActive || lease.Geometry != requested ||
                requested != frameSize || state?.Control.Transport != route)
            {
                await bridge.Release(id,lease.SessionToken);
                return;
            }
            manual = lease;
            manualRoute = route;
            renewed = Environment.TickCount64;
            Journal("Controle manual adquirido");
            Feed.Focus();
        }
        catch { Notify("Controle indisponível. Verifique se outro cliente está usando o iPhone."); }
        finally { taking = false; RenderLive(); }
    }

    private Task ReleaseManual()
    {
        generation++;
        pressed = null;
        if (Feed.IsMouseCaptured) Feed.ReleaseMouseCapture();
        var old = manual;
        manual = null;
        manualRoute = null;
        if (old != null && selectedId != null && adapter != null)
        {
            Journal("Controle manual encerrado");
            releasing = ReleaseToken(adapter,selectedId,old.SessionToken);
        }
        return releasing;
    }

    private async Task ReleaseToken(Mirract bridge,string id,string token)
    {
        try { await bridge.Release(id,token); }
        catch { Notify("Não foi possível confirmar a liberação. Reserva de até 15 s."); }
    }

    private void DropControl()
    {
        _ = ReleaseManual();
        if (physical) RenderLive();
    }

    private async Task Send(string action,object? body)
    {
        if (manual == null || watch == null) return;
        int epoch = generation;
        var ct = watch.Token;
        long queued = Environment.TickCount64;
        bool entered = false;
        if (action != "renew" && (!IsActive || !Feed.IsKeyboardFocused)) return;
        try
        {
            entered = await serial.WaitAsync(600,ct);
            if (epoch != generation || manual == null || selectedId == null || frameSize == null || adapter == null) return;
            if (!entered) throw new TimeoutException();
            var bridge = adapter;
            var id = selectedId;
            var current = await bridge.Status(id,ct);
            if (epoch != generation || manual == null) return;
            if (Environment.TickCount64-queued > 1200 || Environment.TickCount64-lastPaint > 1200 ||
                 !LiveRules.CanSend(current,manual.Geometry,manualRoute,IsActive || (action == "renew" && textWindow?.IsActive == true)) || manual.Geometry != frameSize)
                throw new InvalidOperationException();
            if (action != "renew" && !Feed.IsKeyboardFocused) return;
            if (action == "renew")
            {
                var lease = await bridge.Acquire(id,manual.SessionToken,ct);
                if (epoch != generation || manual == null) { await bridge.Release(id,lease.SessionToken); return; }
                if (lease.Geometry != frameSize || lease.SessionToken != manual.SessionToken) throw new InvalidOperationException();
                renewed = Environment.TickCount64;
            }
            else await bridge.Input(id,manual.SessionToken,action,body!,ct);
        }
        catch
        {
            if (generation == epoch)
            {
                DropControl();
                Notify("Controle interrompido. Confira a tela antes de repetir.");
            }
        }
        finally { if (entered) serial.Release(); }
    }

    private bool renewing;
    private async void RenewIfNeeded()
    {
        if (manual == null || renewing || Environment.TickCount64-renewed < 7000) return;
        if (ownDialog && textWindow?.IsActive != true) { DropControl(); return; }
        renewing = true;
        try { await Send("renew",null); }
        finally { renewing = false; }
    }

    private Pixel? At(MouseEventArgs e)
    {
        if (manual == null || manual.Geometry != frameSize) return null;
        var point = e.GetPosition(Feed);
        return LiveRules.Map(point.X,point.Y,Feed.ActualWidth,Feed.ActualHeight,manual.Geometry);
    }

    private void TouchStart(object sender, MouseButtonEventArgs e)
    {
        if (manual == null || Feed.Source == null) { Notify("Selecione Manual para interagir."); return; }
        if (At(e) is not Pixel p) return;
        Feed.Focus();
        if (Feed.CaptureMouse()) pressed = (p,Environment.TickCount64);
    }

    private void DropGesture(object sender,MouseEventArgs e) => pressed = null;

    private async void TouchEnd(object sender,MouseButtonEventArgs e)
    {
        var start = pressed;
        Feed.ReleaseMouseCapture();
        if (start == null || At(e) is not Pixel p || manual == null) return;
        var q = start.Value.Point;
        string geometryVersion = manual.Geometry.Version;
        double duration = Math.Clamp((Environment.TickCount64-start.Value.Time)/1000d,.08,3);
        if (Math.Abs(p.X-q.X)+Math.Abs(p.Y-q.Y) > 12)
            await Send("swipe",new {x1=q.X,y1=q.Y,x2=p.X,y2=p.Y,duration,geometryVersion});
        else if (duration >= .55) await Send("long-press",new {x=p.X,y=p.Y,duration,geometryVersion});
        else await Send("tap",new {x=p.X,y=p.Y,geometryVersion});
    }

    private long lastScroll;
    private async void ScrollPhone(object sender,MouseWheelEventArgs e)
    {
        if (manual == null || At(e) is not Pixel p || Environment.TickCount64-lastScroll < 300) return;
        Feed.Focus();
        lastScroll = Environment.TickCount64;
        var g = manual.Geometry;
        var dy = Math.Sign(e.Delta)*g.Height/7;
        var mid = Math.Clamp(p.Y,g.Height/4,3*g.Height/4);
        await Send("swipe",new {x1=p.X,y1=mid-dy,x2=p.X,y2=mid+dy,duration=.21,geometryVersion=g.Version});
    }

    private async void PhoneKey(KeyEventArgs e)
    {
        if (e.IsRepeat) return;
        if (e.Key == Key.F9) { DropControl(); e.Handled=true; return; }
        if ((e.Key == Key.F11 && frameSize != null) || (e.Key == Key.Escape && wide))
        {
            wide = !wide;
            LayoutMode();
            Feed.Focus();
            e.Handled = true;
            return;
        }
        if (e.Key == Key.D && Keyboard.Modifiers == ModifierKeys.Control)
        {
            e.Handled=true;
            LiveAction(Devices);
            return;
        }
        if (manual == null || !Feed.IsKeyboardFocused || Keyboard.Modifiers != ModifierKeys.None) return;
        string? key = e.Key switch
        {
            >= Key.A and <= Key.Z => e.Key.ToString(),
            >= Key.D0 and <= Key.D9 => e.Key.ToString()[1..],
            Key.Return => "ENTER", Key.Back => "BACKSPACE", Key.Space => "SPACE",
            Key.Escape => "ESCAPE", Key.Left => "LEFT", Key.Right => "RIGHT",
            Key.Up => "UP", Key.Down => "DOWN", Key.Delete => "DELETE", _ => null
        };
        if (key == null) return;
        e.Handled = true;
        await Send("key",new {key,geometryVersion=manual.Geometry.Version});
    }

    private async void PasteDialog()
    {
        if (manual == null) return;
        var lease = manual;
        var box = new TextBox { AcceptsReturn=true,MaxLength=2000,Height=115,Padding=new Thickness(8),
            Margin=new Thickness(0,16,0,16),TextWrapping=TextWrapping.Wrap,VerticalScrollBarVisibility=ScrollBarVisibility.Auto };
        var send = new Button { Content="Inserir no campo ativo",Style=(Style)FindResource("Primary") };
        var dialog = new Window { Owner=this,Title="Inserir texto",Width=420,SizeToContent=SizeToContent.Height,
            WindowStartupLocation=WindowStartupLocation.CenterOwner,ShowInTaskbar=false,Style=(Style)FindResource("Shell") };
        var panel = new StackPanel {Margin=new Thickness(18)};
        panel.Children.Add(new TextBlock {Text="O texto substituirá a área de transferência do iPhone. Confirme o campo no aparelho. O iOS pode pedir para permitir a colagem.", TextWrapping=TextWrapping.Wrap});
        panel.Children.Add(box);
        panel.Children.Add(send);
        panel.Children.Add(new Button {Content="Cancelar",IsCancel=true});
        dialog.Content=panel;
        dialog.Loaded+=(_,_)=>box.Focus();
        send.Click+=(_,_)=>dialog.DialogResult=true;
        textWindow=dialog;
        ownDialog=true;
        bool accepted;
        try { accepted=dialog.ShowDialog()==true; }
        finally { ownDialog=false; textWindow=null; }
        string text=box.Text.Replace("\r\n","\n");
        box.Clear();
        if (!accepted || text.Length==0) return;
        if (manual!=lease || Environment.TickCount64-renewed>13500 || !IsActive)
        {
            DropControl();
            Notify("Reserva expirada. Confira o campo e selecione Manual novamente.");
            return;
        }
        Feed.Focus();
        await Send("text",new {text,geometryVersion=lease.Geometry.Version});
        if (manual!=null) Notify("Confira a colagem no iPhone.");
    }
}
