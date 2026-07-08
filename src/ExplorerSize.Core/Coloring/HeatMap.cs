namespace ExplorerSize.Core.Coloring;

public readonly record struct HeatColor(byte R, byte G, byte B);

/// <summary>Maps each node's size relative to its largest sibling onto a cool-to-warm gradient.</summary>
public static class HeatMap
{
    public static double Normalize(long value, long maxSiblingValue)
    {
        if (maxSiblingValue <= 0)
        {
            return 0d;
        }

        var ratio = (double)value / maxSiblingValue;
        return Math.Clamp(ratio, 0d, 1d);
    }

    public static HeatColor ToColor(double intensity)
    {
        intensity = Math.Clamp(intensity, 0d, 1d);

        var cool = new HeatColor(60, 110, 180);
        var mid = new HeatColor(220, 170, 60);
        var warm = new HeatColor(200, 70, 60);

        return intensity < 0.5
            ? Lerp(cool, mid, intensity / 0.5)
            : Lerp(mid, warm, (intensity - 0.5) / 0.5);
    }

    public static HeatColor ColorFor(long value, long maxSiblingValue) =>
        ToColor(Normalize(value, maxSiblingValue));

    private static HeatColor Lerp(HeatColor a, HeatColor b, double t)
    {
        t = Math.Clamp(t, 0d, 1d);
        return new HeatColor(
            (byte)Math.Round(a.R + (b.R - a.R) * t),
            (byte)Math.Round(a.G + (b.G - a.G) * t),
            (byte)Math.Round(a.B + (b.B - a.B) * t));
    }
}
