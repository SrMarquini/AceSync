namespace AceSync.Core;

/// <summary>Small timestamped buffer for local A/V correction. The default path allocates no frame history.</summary>
public sealed class VideoDelay
{
    private const int LimitBytes = 48 * 1024 * 1024;
    private readonly Queue<(long Due, byte[] Pixels)> waiting = new();
    private readonly Stack<byte[]> pool = new();
    private int allocated;
    public int Milliseconds { get; }
    public int Count => waiting.Count;

    public VideoDelay(int milliseconds)
    {
        if (milliseconds is < 0 or > 150) throw new ArgumentOutOfRangeException(nameof(milliseconds));
        Milliseconds = milliseconds;
    }

    public bool QueueFrame(byte[] pixels, long now)
    {
        if (Milliseconds == 0 || pixels.Length == 0) return false;
        if (!pool.TryPop(out var copy))
        {
            if (allocated >= 20 || pixels.Length > LimitBytes/(allocated+1)) return false;
            copy = new byte[pixels.Length];
            allocated++;
        }
        if (copy.Length != pixels.Length) throw new InvalidOperationException("Geometry changed");
        pixels.CopyTo(copy,0);
        waiting.Enqueue((now + Milliseconds,copy));
        return true;
    }

    // The callback must finish copying synchronously. Older due frames are not replayed.
    public void PresentDue(long now, Action<byte[]> display)
    {
        byte[]? latest=null;
        while (waiting.TryPeek(out var next) && next.Due<=now)
        {
            if (latest!=null) pool.Push(latest);
            latest=waiting.Dequeue().Pixels;
        }
        if (latest==null) return;
        try { display(latest); }
        finally { pool.Push(latest); }
    }
}
