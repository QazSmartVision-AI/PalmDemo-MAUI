namespace PalmDemo.Services;

/// <summary>
/// Where a live palm must be: Guide holds the whole palm, as parts of the frame (none: anywhere in it); its middle may
/// be MaxOffCenter from the frame's; it may move MaxShift between frames and still count as held still; MinSpan is its
/// smallest size, as a part of the short side.
/// </summary>
public sealed record Zone(RectF? Guide, double MaxOffCenter, double MaxShift, double MinSpan)
{
    /// <summary>Strict: an enrolled scan is used for every later match.</summary>
    public static readonly Zone Enrollment = new(new RectF(0.09f, 0.15f, 0.82f, 0.70f), 0.10, 0.07, 0.5);
    /// <summary>Loose, so that identifying stays quick: the palm only has to be whole in the frame.</summary>
    public static readonly Zone Identification = new(null, 0, 0.12, 0.4);
}

/// <summary>Decides when a live frame is good enough to use.</summary>
public sealed class PalmGate(Zone zone)
{
    public const string NoPalm = "Show your open palm";
    public const string Still = "Hold still…";
    private const int StillFrames = 2;

    private double _x, _y;
    private int _still;

    public void Reset() => _still = 0;

    /// <summary>The hint to show, or null when this frame can be used.</summary>
    public string? Check(Palm? palm, int width, int height)
    {
        string Refuse(string hint)
        {
            Reset();
            return hint;
        }
        if (palm is null) return Refuse(NoPalm);
        if (!palm.Usable) return Refuse("Turn your palm toward the camera");
        var w = palm.Right - palm.Left;
        var h = palm.Bottom - palm.Top;
        var cx = palm.Left + w / 2;
        var cy = palm.Top + h / 2;
        double side = Math.Min(width, height);
        if (Math.Max(w, h) < zone.MinSpan * side) return Refuse("Move your palm closer");
        if (zone.Guide is { } g)
        {
            if (w > g.Width * width || h > g.Height * height) return Refuse("Move your palm farther away");
            if (palm.Left < g.Left * width || palm.Top < g.Top * height ||
                palm.Right > g.Right * width || palm.Bottom > g.Bottom * height ||
                Math.Abs(cx - width / 2.0) > zone.MaxOffCenter * width ||
                Math.Abs(cy - height / 2.0) > zone.MaxOffCenter * height)
                return Refuse("Put your whole palm in the center of the frame");
        }
        else if (palm.Left < 1 || palm.Top < 1 || palm.Right > width - 1 || palm.Bottom > height - 1)
        {
            return Refuse("Keep your whole palm in view");
        }
        var moved = Math.Sqrt((cx - _x) * (cx - _x) + (cy - _y) * (cy - _y));
        _still = _still > 0 && moved < zone.MaxShift * side ? _still + 1 : 1;
        _x = cx;
        _y = cy;
        return _still < StillFrames ? Still : null;
    }

    /// <summary>Whether the palm reaches the edge of the image, so part of it is probably missing.</summary>
    public static bool IsCut(Palm palm, int width, int height)
    {
        var margin = 0.01 * Math.Min(width, height);
        return palm.Left < margin || palm.Top < margin || palm.Right > width - margin || palm.Bottom > height - margin;
    }
}
