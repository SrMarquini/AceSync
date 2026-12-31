namespace AceSync.Core;

public enum Source { IPhone, Pixel }
public enum Access { Observe, Manual, Agent }
public enum Link { Live, Closed, Lost, MissingEngine, NoDevice }

public sealed record Device(string Name, string SystemName, string Input, int Width, int Height, int Battery);

/// <summary>In-memory simulation only. Time is monotonic and independent of the UI timer.</summary>
public sealed class Session(Func<long> milliseconds)
{
    private static readonly Device[] Devices =
    [
        new("iPhone 16", "iOS", "Wi-Fi", 1179, 2556, 86),
        new("Pixel 9", "Android", "USB-C", 1080, 2424, 72)
    ];
    private long start = milliseconds();
    private long deadline;
    private Access access;
    private readonly List<string> events = ["iPhone 16 · Sessão simulada iniciada"];
    public IReadOnlyList<string> Events => events;
    public Source Source { get; private set; }
    public Device Device => Devices[(int)Source];
    public Link State { get; private set; } = Link.Live;
    public bool Live => State == Link.Live;
    public bool Landscape { get; private set; }
    public bool Audio { get; private set; } = true;
    public bool Recording { get; private set; }
    public long Revision { get; private set; }
    public TimeSpan Elapsed => TimeSpan.FromMilliseconds(Live ? milliseconds() - start : 0);
    public int Remaining => (int)Math.Max(0, (deadline - milliseconds() + 999) / 1000);
    public Access Mode => access == Access.Agent && Remaining == 0 ? Access.Observe : access;
    public string Resolution => Landscape ? $"{Device.Height} × {Device.Width}" : $"{Device.Width} × {Device.Height}";

    private void Log(string message)
    {
        events.Insert(0, $"{Device.Name} · {message}");
        if (events.Count > 100) events.RemoveAt(100);
    }

    public void Reset(Link state, Source? source = null)
    {
        if (Recording) Log("Gravação simulada encerrada");
        if (source.HasValue) Source = source.Value;
        State = state;
        Revision++;
        access = Access.Observe;
        deadline = 0;
        start = milliseconds();
        Audio = Live;
        Landscape = Recording = false;
        Log(state switch {
            Link.Live => "Sessão iniciada", Link.Closed => "Sessão encerrada",
            Link.Lost => "Conexão perdida", Link.MissingEngine => "Motor indisponível",
            _ => "Sem dispositivo"
        });
    }

    public void SetManual(bool manual)
    {
        if (!Live) return;
        access = manual ? Access.Manual : Access.Observe;
        deadline = 0;
        Log(manual ? "Controle manual" : "Apenas observação");
    }

    public bool Authorize(long expectedRevision)
    {
        if (!Live || expectedRevision != Revision || Mode == Access.Agent) return false;
        deadline = milliseconds() + 60_000;
        access = Access.Agent;
        Log("Codex autorizado no Mirract Lab por 60 s");
        return true;
    }

    public bool Expire()
    {
        if (access != Access.Agent || Remaining > 0) return false;
        access = Access.Observe;
        Log("Autorização expirada");
        return true;
    }

    public void Rotate()
    {
        if (!Live) return;
        Revision++;
        Landscape = !Landscape;
        SetManual(false);
        Log($"Tela girada para {Resolution}");
    }

    public void ToggleAudio()
    {
        if (!Live) return;
        Audio = !Audio;
        Log(Audio ? "Áudio ativado" : "Áudio silenciado");
    }

    public void ToggleRecording()
    {
        if (!Live) return;
        Recording = !Recording;
        Log(Recording ? "Gravação simulada iniciada" : "Gravação simulada encerrada");
    }

    public void Capture()
    {
        if (Live) Log("Captura simulada · Nenhum arquivo salvo");
    }
}
