using AVAWolf3D.Engine;

namespace AVAWolf3D.Render;

/// <summary>A 64×64 picture as ARGB pixels; 0 is see-through.</summary>
public sealed class Pix
{
    public const int Size = 64;
    public readonly int[] P = new int[Size * Size];

    public uint this[int x, int y] => (uint)P[(y & 63) * Size + (x & 63)];

    public void Set(int x, int y, uint c)
    {
        if ((uint)x < Size && (uint)y < Size) P[y * Size + x] = (int)c;
    }

    public void Fill(Func<int, int, uint> f)
    {
        for (int y = 0; y < Size; y++)
            for (int x = 0; x < Size; x++) P[y * Size + x] = (int)f(x, y);
    }

    public void Rect(double x0, double y0, double x1, double y1, uint c)
    {
        for (int y = (int)Math.Floor(y0); y < Math.Ceiling(y1); y++)
            for (int x = (int)Math.Floor(x0); x < Math.Ceiling(x1); x++) Set(x, y, c);
    }

    /// <summary>A filled ellipse, lit from the upper left so it looks round.</summary>
    public void Ball(double cx, double cy, double rx, double ry, uint c, double light = 0.55)
    {
        for (int y = (int)(cy - ry - 1); y <= cy + ry + 1; y++)
            for (int x = (int)(cx - rx - 1); x <= cx + rx + 1; x++)
            {
                double nx = (x + 0.5 - cx) / rx, ny = (y + 0.5 - cy) / ry, d = nx * nx + ny * ny;
                if (d > 1) continue;
                double k = 1 + light * (-(nx * 0.55 + ny * 0.75)) - 0.25 * d;
                Set(x, y, Art.Mul(c, k));
            }
    }

    public void Disc(double cx, double cy, double r, uint c) => Ball(cx, cy, r, r, c, 0);

    public void Line(double x0, double y0, double x1, double y1, double w, uint c)
    {
        double len = Math.Max(1, Math.Sqrt((x1 - x0) * (x1 - x0) + (y1 - y0) * (y1 - y0)));
        for (double t = 0; t <= 1; t += 0.5 / len)
        {
            double x = x0 + (x1 - x0) * t, y = y0 + (y1 - y0) * t;
            Rect(x - w / 2, y - w / 2, x + w / 2, y + w / 2, c);
        }
    }

    /// <summary>A column of the picture shaded side to side, like a cylinder (a pipe, a can).</summary>
    public void Tube(double x0, double x1, double y0, double y1, uint c)
    {
        for (int x = (int)x0; x < x1; x++)
        {
            double u = (x + 0.5 - x0) / (x1 - x0) * 2 - 1;
            double k = 0.55 + 0.6 * Math.Cos(u * 1.4 + 0.35);
            Rect(x, y0, x + 1, y1, Art.Mul(c, k));
        }
    }

    public Pix Tint(uint c, double t)
    {
        var p = new Pix();
        for (int i = 0; i < P.Length; i++) p.P[i] = P[i] == 0 ? 0 : (int)Art.Mix((uint)P[i], c, t);
        return p;
    }
}

/// <summary>
/// Every wall, floor, door and sprite in the game, drawn in code once at start-up: no image files. Pure pixel work,
/// with no Avalonia in it.
/// </summary>
public static partial class Art
{
    public static uint Mul(uint c, double k)
    {
        uint a = c & 0xFF000000;
        uint r = (uint)Math.Clamp(((c >> 16) & 0xFF) * k, 0, 255), g = (uint)Math.Clamp(((c >> 8) & 0xFF) * k, 0, 255), b = (uint)Math.Clamp((c & 0xFF) * k, 0, 255);
        return a | r << 16 | g << 8 | b;
    }

    public static uint Mix(uint a, uint b, double t)
    {
        t = Math.Clamp(t, 0, 1);
        uint Ch(int s) => (uint)(((a >> s) & 0xFF) + ((((b >> s) & 0xFF) - (double)((a >> s) & 0xFF)) * t));
        return 0xFF000000 | Ch(16) << 16 | Ch(8) << 8 | Ch(0);
    }

    public static double Noise(int x, int y, int salt)
    {
        uint h = (uint)(x * 73856093) ^ (uint)(y * 19349663) ^ (uint)(salt * 83492791);
        h ^= h >> 13;
        h *= 0x5bd1e995;
        h ^= h >> 15;
        return (h & 0xFFFF) / 65535.0;
    }

    /// <summary>Noise smoothed over a few pixels, wrapping at the edge so textures tile.</summary>
    public static double Smooth(int x, int y, int salt, int cell)
    {
        double fx = (double)x / cell, fy = (double)y / cell;
        int x0 = (int)Math.Floor(fx), y0 = (int)Math.Floor(fy), n = 64 / cell;
        double tx = fx - x0, ty = fy - y0;
        double N(int a, int b) => Noise(((a % n) + n) % n, ((b % n) + n) % n, salt);
        double top = N(x0, y0) + (N(x0 + 1, y0) - N(x0, y0)) * tx, bot = N(x0, y0 + 1) + (N(x0 + 1, y0 + 1) - N(x0, y0 + 1)) * tx;
        return top + (bot - top) * ty;
    }

    internal static uint Grain(uint c, int x, int y, int salt, double amount) =>
        Mul(c, 1 + (Noise(x, y, salt) - 0.5) * amount + (Smooth(x, y, salt + 1, 8) - 0.5) * amount);
}
