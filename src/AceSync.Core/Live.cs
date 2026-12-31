namespace AceSync.Core;

public record PhoneInfo(string Id, string Model, string Connection, bool Online, bool Capturing,
    bool ControlAvailable, string? ControlTransport, Capabilities Capabilities, FrameSize Geometry);
public record Capabilities(bool Screenshot, bool Tap, bool Swipe, bool Keyboard, bool TextInput);
public record FrameSize(int Width, int Height, string Version);
public record Ownership(bool Available, bool Acquired, string? Transport);
public record PhoneState(bool Online, bool Capturing, Ownership Control, FrameSize Geometry, Capabilities Capabilities);
public record Reservation(string SessionToken, FrameSize Geometry);
public record Frame(byte[] Bytes, string Version);
public readonly record struct Pixel(int X, int Y);

public static class LiveRules
{
    public static PhoneInfo? Select(IEnumerable<PhoneInfo> phones, string? selected)
    {
        var usb = phones.Where(d => d.Online && d.Model == "iPhone17,3" &&
            string.Equals(d.Connection, "usb", StringComparison.OrdinalIgnoreCase)).ToArray();
        if (selected != null) return usb.FirstOrDefault(p => p.Id == selected);
        return usb.Length == 1 ? usb[0] : null;
    }

    public static bool CanSend(PhoneState s, FrameSize frame, string? route, bool focused) =>
        focused && s.Online && s.Capturing && s.Control.Available && s.Control.Acquired &&
        !string.IsNullOrEmpty(route) && s.Control.Transport == route &&
        frame.Width > 0 && frame.Height > 0 && !string.IsNullOrEmpty(frame.Version) && frame == s.Geometry;

    // Inverse of WPF Stretch.Uniform. Reject the letterbox rather than mapping it to screen edges.
    public static Pixel? Map(double x, double y, double width, double height, FrameSize frame)
    {
        if (width <= 0 || height <= 0 || frame.Width <= 0 || frame.Height <= 0) return null;
        double scale = Math.Min(width / frame.Width, height / frame.Height);
        double px = (x - (width - frame.Width * scale) / 2) / scale;
        double py = (y - (height - frame.Height * scale) / 2) / scale;
        return px >= 0 && py >= 0 && px < frame.Width && py < frame.Height ? new Pixel((int)px,(int)py) : null;
    }
}
