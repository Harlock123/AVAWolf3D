using System.Globalization;
using Avalonia;
using Avalonia.Media;
using System.Runtime.InteropServices;
using Avalonia.Media.Imaging;
using Avalonia.Platform;
using AVAWolf3D.Engine;
using AVAWolf3D.Render;

namespace AVAWolf3D.Views;

public sealed partial class GameCanvas
{
    private static readonly Dictionary<uint, IBrush> BrushCache = [];
    private static readonly Dictionary<(uint, double), Pen> PenCache = [];
    private static readonly Typeface Retro = new(new FontFamily("avares://AVAWolf3D/Assets/Fonts#VT323"));

    public static IBrush Brush(uint argb)
    {
        if (!BrushCache.TryGetValue(argb, out var b))
            BrushCache[argb] = b = new SolidColorBrush(Color.FromUInt32(argb)).ToImmutable();
        return b;
    }

    private static Pen Pen(uint argb, double width = 1)
    {
        if (!PenCache.TryGetValue((argb, width), out var p))
            PenCache[(argb, width)] = p = new Pen(Brush(argb), width, lineCap: PenLineCap.Round, lineJoin: PenLineJoin.Round);
        return p;
    }

    private const uint White = 0xFFF2F2FF, Yellow = 0xFFFFE14A, Red = 0xFFFF4A3A, Dim = 0xFF8A9AC8, Cyan = 0xFF6AE8FF, Orange = 0xFFFF9A30;

    private static void Text(DrawingContext dc, string text, Point at, double size, uint colour, bool center = false, bool right = false, bool shadow = true)
    {
        var ft = new FormattedText(text, CultureInfo.InvariantCulture, FlowDirection.LeftToRight, Retro, size, Brush(colour));
        double x = center ? at.X - ft.Width / 2 : right ? at.X - ft.Width : at.X;
        if (shadow) dc.DrawText(new FormattedText(text, CultureInfo.InvariantCulture, FlowDirection.LeftToRight, Retro, size, Brush(0xC0000000)), new Point(x + 2, at.Y - ft.Height / 2 + 2));
        dc.DrawText(ft, new Point(x, at.Y - ft.Height / 2));
    }

    private static void Poly(DrawingContext dc, uint fill, uint? edge, double width, params Point[] pts)
    {
        var g = new StreamGeometry();
        using (var c = g.Open())
        {
            c.BeginFigure(pts[0], true);
            foreach (var p in pts.Skip(1)) c.LineTo(p);
            c.EndFigure(true);
        }
        dc.DrawGeometry(fill == 0 ? null : Brush(fill), edge is { } e ? Pen(e, width) : null, g);
    }

    private static uint Alpha(uint c, double a) => (uint)(Math.Clamp(a, 0, 1) * 255) << 24 | (c & 0xFFFFFF);

    private static uint Hash(int x, int y, int salt)
    {
        uint h = (uint)(x * 73856093) ^ (uint)(y * 19349663) ^ (uint)(salt * 83492791);
        h ^= h >> 13;
        h *= 0x5bd1e995;
        h ^= h >> 15;
        return h;
    }

    // ───────────────────────────── the view ─────────────────────────────

    private readonly Renderer _renderer = new();
    private WriteableBitmap? _frame;

    /// <summary>Renders the world as the player sees it and shows it over the top 640 rows, the pixels left sharp.</summary>
    private void DrawView(DrawingContext dc, World w)
    {
        _renderer.Draw(w);
        _frame ??= new WriteableBitmap(new PixelSize(Renderer.Width, Renderer.Height), new Vector(96, 96), PixelFormat.Bgra8888, AlphaFormat.Opaque);
        using (var fb = _frame.Lock())
        {
            if (fb.RowBytes == Renderer.Width * 4) Marshal.Copy(_renderer.Pixels, 0, fb.Address, _renderer.Pixels.Length);
            else
                for (int y = 0; y < Renderer.Height; y++)
                    Marshal.Copy(_renderer.Pixels, y * Renderer.Width, fb.Address + y * fb.RowBytes, Renderer.Width);
        }
        using (dc.PushRenderOptions(new RenderOptions { BitmapInterpolationMode = BitmapInterpolationMode.None }))
            dc.DrawImage(_frame, new Rect(0, 0, Renderer.Width, Renderer.Height), new Rect(0, 0, W, ViewHeight));
    }

    /// <summary>The weapon in hand, swaying as you walk and kicking when it fires.</summary>
    private static void DrawWeapon(DrawingContext dc, Player p)
    {
        double sway = Math.Sin(p.Bob * 0.5) * 14, lift = Math.Abs(Math.Cos(p.Bob * 0.5)) * 9;
        bool auto = p.Weapon is Weapon.MachineGun or Weapon.RotaryGun;
        double kickTime = auto ? 0.06 : 0.15;
        double kick = p.SinceShot < kickTime ? (1 - p.SinceShot / kickTime) * (auto ? 12 : 26) : 0;
        double cx = 540 + sway, by = ViewHeight + 10 + lift + kick;
        bool flash = p.SinceShot < (auto ? 0.04 : 0.07) && p.Weapon != Weapon.Knife;
        uint skin = 0xFFD8A078, sleeve = 0xFF3A4A3A, metal = 0xFF3A3E46, light = 0xFF8A909A, dark = 0xFF101010;
        switch (p.Weapon)
        {
            case Weapon.Knife:
            {
                // A stab: out and back.
                double stab = p.SinceShot < 0.3 ? Math.Sin(p.SinceShot / 0.3 * Math.PI) : 0;
                double kx = cx + 60 - stab * 70, ky = by - stab * 110;
                Poly(dc, sleeve, dark, 3, P(kx - 30, ViewHeight + 40), P(kx - 10, ky - 90), P(kx + 60, ky - 90), P(kx + 90, ViewHeight + 40));
                Poly(dc, skin, dark, 3, P(kx - 4, ky - 80), P(kx + 2, ky - 150), P(kx + 56, ky - 150), P(kx + 56, ky - 80));
                Poly(dc, 0xFF4A2A14, dark, 3, P(kx + 14, ky - 140), P(kx + 18, ky - 190), P(kx + 40, ky - 190), P(kx + 44, ky - 140));
                Poly(dc, 0xFFC8CCD4, dark, 3, P(kx + 18, ky - 190), P(kx + 22, ky - 300), P(kx + 30, ky - 316), P(kx + 40, ky - 190));
                dc.DrawLine(Pen(0xFFF0F4FF, 3), P(kx + 25, ky - 196), P(kx + 26, ky - 296));
                dc.FillRectangle(Brush(0xFF8A8A90), new Rect(kx + 8, ky - 196, 44, 8));
                break;
            }
            case Weapon.Pistol:
                Poly(dc, sleeve, dark, 3, P(cx - 60, by), P(cx - 30, by - 100), P(cx + 40, by - 100), P(cx + 70, by));
                Poly(dc, skin, dark, 3, P(cx - 34, by - 90), P(cx - 26, by - 150), P(cx + 30, by - 150), P(cx + 38, by - 90));
                Poly(dc, metal, dark, 3, P(cx - 22, by - 140), P(cx - 14, by - 232), P(cx + 14, by - 232), P(cx + 22, by - 140));
                dc.FillRectangle(Brush(light), new Rect(cx - 12, by - 228, 6, 80));
                dc.DrawEllipse(Brush(dark), null, new Point(cx, by - 232), 9, 5);
                if (flash) Burst(dc, new Point(cx, by - 246), 40);
                break;
            case Weapon.MachineGun:
                Poly(dc, sleeve, dark, 3, P(cx - 120, by), P(cx - 70, by - 100), P(cx + 70, by - 100), P(cx + 120, by));
                Poly(dc, metal, dark, 3, P(cx - 44, by - 90), P(cx - 26, by - 250), P(cx + 26, by - 250), P(cx + 44, by - 90));
                // The barrel jacket, with its cooling holes.
                for (int i = 0; i < 5; i++) dc.DrawEllipse(Brush(dark), null, new Point(cx, by - 230 + i * 22), 6, 4);
                dc.FillRectangle(Brush(light), new Rect(cx - 22, by - 246, 6, 150));
                dc.DrawEllipse(Brush(dark), null, new Point(cx, by - 250), 11, 6);
                Poly(dc, 0xFF22242A, dark, 3, P(cx + 30, by - 150), P(cx + 110, by - 170), P(cx + 118, by - 146), P(cx + 36, by - 126));
                Poly(dc, skin, dark, 3, P(cx - 96, by - 40), P(cx - 70, by - 110), P(cx - 34, by - 106), P(cx - 46, by - 30));
                if (flash) Burst(dc, new Point(cx, by - 266), 48);
                break;
            default:
            {
                Poly(dc, sleeve, dark, 3, P(cx - 150, by), P(cx - 90, by - 110), P(cx + 90, by - 110), P(cx + 150, by));
                Poly(dc, 0xFF2A2C32, dark, 3, P(cx - 90, by - 70), P(cx - 70, by - 150), P(cx + 70, by - 150), P(cx + 90, by - 70));
                // Six barrels round a spindle, turning while it fires.
                double spin = p.SinceShot < 0.2 ? p.SinceShot * 40 : 0;
                for (int i = 0; i < 6; i++)
                {
                    double a = spin + i * Math.PI / 3;
                    double bx = cx + Math.Cos(a) * 26, depth = Math.Sin(a);
                    uint c = depth > 0 ? 0xFF6A6E76u : 0xFF3A3E46u;
                    Poly(dc, c, dark, 2, P(bx - 8, by - 130), P(bx - 6, by - 300 - depth * 10), P(bx + 6, by - 300 - depth * 10), P(bx + 8, by - 130));
                    dc.DrawEllipse(Brush(dark), null, new Point(bx, by - 300 - depth * 10), 6, 4);
                }
                dc.FillRectangle(Brush(0xFF4A4E56), new Rect(cx - 40, by - 200, 80, 14));
                dc.FillRectangle(Brush(0xFF4A4E56), new Rect(cx - 40, by - 270, 80, 10));
                Poly(dc, skin, dark, 3, P(cx - 120, by - 50), P(cx - 100, by - 120), P(cx - 60, by - 116), P(cx - 70, by - 40));
                Poly(dc, skin, dark, 3, P(cx + 120, by - 50), P(cx + 100, by - 120), P(cx + 60, by - 116), P(cx + 70, by - 40));
                if (flash) Burst(dc, new Point(cx + Math.Cos(spin) * 26, by - 316), 56);
                break;
            }
        }
    }

    private static Point P(double x, double y) => new(x, y);

    private static void Burst(DrawingContext dc, Point at, double r)
    {
        var pts = new List<Point>();
        for (int i = 0; i < 16; i++)
        {
            double a = i * Math.PI / 8, k = i % 2 == 0 ? r : r * 0.45;
            pts.Add(new Point(at.X + Math.Cos(a) * k, at.Y + Math.Sin(a) * k * 0.8));
        }
        Poly(dc, 0xE0FFD040, null, 0, [.. pts]);
        dc.DrawEllipse(Brush(0xFFFFFFE0), null, at, r * 0.3, r * 0.24);
    }

    // ───────────────────────────── the face ─────────────────────────────

    /// <summary>
    /// The agent's face in the status bar: glancing about, battered more as health falls, grinning at a new gun,
    /// looking toward the last shot, and grey when it's over.
    /// </summary>
    private void DrawFace(DrawingContext dc, Rect r, Player p)
    {
        double cx = r.Center.X, cy = r.Center.Y + 6;
        int stage = p.Health <= 0 ? 6 : Math.Clamp((100 - p.Health) / 17, 0, 5);
        bool dead = p.Health <= 0;
        uint skin = dead ? 0xFF9A9A90 : stage >= 4 ? 0xFFC88A70 : 0xFFD8A078;
        dc.FillRectangle(Brush(0xFF1A2A1A), r);
        // Shoulders and collar.
        Poly(dc, 0xFF3A4A30, 0xFF101010, 2, P(cx - 44, r.Bottom), P(cx - 34, cy + 30), P(cx + 34, cy + 30), P(cx + 44, r.Bottom));
        dc.DrawEllipse(Brush(skin), Pen(0xFF101010, 2), new Point(cx, cy), 27, 33);
        // Short dark hair and a beret.
        Poly(dc, 0xFF2A3A20, 0xFF101010, 2, P(cx - 30, cy - 14), P(cx - 24, cy - 40), P(cx + 18, cy - 44), P(cx + 34, cy - 26), P(cx + 28, cy - 14));
        dc.FillRectangle(Brush(0xFFC0A040), new Rect(cx - 20, cy - 26, 7, 7));
        // Where the eyes look: about, now and then; at the last shot when hurt.
        int glance = (int)(_clock / 1.3) % 4;
        int look = p.Hurt > 0.2 ? p.HitFrom : glance == 1 ? -1 : glance == 3 ? 1 : 0;
        double ex = look * 4;
        if (dead)
        {
            foreach (int s in new[] { -1, 1 })
            {
                dc.DrawLine(Pen(0xFF101010, 3), P(cx + s * 11 - 5, cy - 9), P(cx + s * 11 + 5, cy - 1));
                dc.DrawLine(Pen(0xFF101010, 3), P(cx + s * 11 + 5, cy - 9), P(cx + s * 11 - 5, cy - 1));
            }
        }
        else
            foreach (int s in new[] { -1, 1 })
            {
                dc.DrawEllipse(Brush(0xFFF0F0E8), null, new Point(cx + s * 11, cy - 5), 6, stage >= 5 && s == 1 ? 2 : 4.5);
                dc.DrawEllipse(Brush(0xFF2A4A6A), null, new Point(cx + s * 11 + ex, cy - 5), 2.6, 2.6);
                dc.DrawLine(Pen(0xFF3A2414, 3), P(cx + s * 11 - 7, cy - 13 - (p.Grin > 0 ? 2 : 0)), P(cx + s * 11 + 7, cy - 13 + (stage >= 3 ? s * 2 : 0)));
            }
        dc.DrawLine(Pen(Alpha(0xFF8A5A40, 0.8), 2), P(cx, cy - 2), P(cx - 2, cy + 8));
        if (p.Grin > 0 && !dead)
        {
            Poly(dc, 0xFF5A1010, 0xFF101010, 2, P(cx - 13, cy + 13), P(cx + 13, cy + 13), P(cx + 8, cy + 21), P(cx - 8, cy + 21));
            dc.FillRectangle(Brush(0xFFF0F0E8), new Rect(cx - 11, cy + 13, 22, 3));
        }
        else dc.DrawLine(Pen(0xFF5A2A20, 3), P(cx - 9, cy + 16 + (stage >= 3 ? 1 : 0)), P(cx + 9, cy + 16 - (stage >= 4 ? 2 : 0)));
        // The damage: bruises, then cuts, then blood.
        if (stage >= 2) dc.DrawEllipse(Brush(Alpha(0xFF6A3A6A, 0.5)), null, new Point(cx + 14, cy + 6), 7, 5);
        if (stage >= 3) dc.DrawLine(Pen(0xFFA01010, 2.5), P(cx - 22, cy - 16), P(cx - 12, cy - 22));
        if (stage >= 4)
        {
            dc.DrawLine(Pen(0xFFB01010, 3), P(cx - 18, cy - 2), P(cx - 20, cy + 18));
            dc.DrawLine(Pen(0xFFB01010, 2), P(cx + 6, cy + 18), P(cx + 4, cy + 28));
        }
        if (stage >= 5) dc.DrawEllipse(Brush(Alpha(0xFFA00808, 0.6)), null, new Point(cx - 6, cy - 22), 12, 6);
    }
}
