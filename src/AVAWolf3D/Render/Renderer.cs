using AVAWolf3D.Engine;

namespace AVAWolf3D.Render;

/// <summary>
/// Draws the player's view into a pixel buffer: the flat ceiling and floor, the walls a column at a time from
/// <see cref="Raycaster"/>, then every sprite back to front, clipped against each column's wall distance. Pure
/// pixel work with no Avalonia in it, so tests can check what it draws.
/// </summary>
public sealed class Renderer
{
    public const int Width = 512, Height = 320;
    /// <summary>The camera plane's half-width: about a 66° field of view.</summary>
    public const double Plane = 0.66;

    public int[] Pixels { get; } = new int[Width * Height];
    /// <summary>How far away the wall in each column is, straight ahead.</summary>
    public double[] Depth { get; } = new double[Width];

    /// <summary>The castle is lit throughout, so far walls only dim a little; the faces along y are darker.</summary>
    private static uint Shade(uint c, double dist, double side = 1) => Art.Mul(c, Math.Clamp(side / (1 + dist * 0.045), 0.3, 1.1));

    public void Draw(World w)
    {
        var p = w.Player;
        double dx = p.DirX, dy = p.DirY, px = -dy * Plane, py = dx * Plane;
        double ox = p.X, oy = p.Y;
        var look = w.Plan.Look;
        var (ceiling, floor) = Art.Flats(look);
        var pix = Pixels;
        int half = Height / 2;
        int bob = (int)Math.Round(Math.Sin(p.Bob) * 3);

        // Flat ceiling and floor, a little darker toward the horizon.
        for (int y = 0; y < Height; y++)
        {
            int row = y - half - bob;
            double k = 0.62 + 0.42 * Math.Min(1, Math.Abs(row) / (double)half);
            int c = (int)Art.Mul(row < 0 ? ceiling : floor, k);
            Array.Fill(pix, c, y * Width, Width);
        }

        // Walls, a column at a time.
        for (int x = 0; x < Width; x++)
        {
            double cam = 2.0 * x / Width - 1;
            double rdx = dx + px * cam, rdy = dy + py * cam;
            var hit = Raycaster.Cast(w.Map, ox, oy, rdx, rdy);
            double dist = Math.Max(0.05, hit.Distance);
            Depth[x] = hit.Hit ? dist : double.MaxValue;
            if (!hit.Hit) continue;
            var tex = Art.Wall(look, hit.Cell);
            int tx = Math.Clamp((int)(hit.WallX * 64), 0, 63);
            int lineH = (int)(Height / dist);
            int top = half + bob - lineH / 2;
            int y0 = Math.Max(0, top), y1 = Math.Min(Height, top + lineH);
            double side = hit.SideY ? 0.72 : 1;
            for (int y = y0; y < y1; y++)
            {
                int ty = Math.Clamp((int)((y - top) * 64.0 / lineH), 0, 63);
                pix[y * Width + x] = (int)Shade(tex[tx, ty], dist, side);
            }
        }

        DrawSprites(w, dx, dy, px, py, bob);
    }

    private readonly List<(double X, double Y, Pix Pic, double Dist, double Scale, bool Flip)> _sprites = [];

    private void DrawSprites(World w, double dx, double dy, double px, double py, int bob)
    {
        var p = w.Player;
        _sprites.Clear();
        foreach (var t in w.Things)
            if (!t.Taken) _sprites.Add((t.X, t.Y, Art.Thing(t.Kind), 0, 1, false));
        foreach (var e in w.Enemies)
        {
            var (frame, flip) = Art.FrameOf(e, p.X, p.Y, -dy, dx);
            _sprites.Add((e.X, e.Y, Art.Enemy(e.Kind, frame), 0, e.Kind == EnemyKind.Baron ? 1.3 : 1, flip));
        }
        for (int i = 0; i < _sprites.Count; i++)
        {
            var s = _sprites[i];
            _sprites[i] = s with { Dist = (s.X - p.X) * (s.X - p.X) + (s.Y - p.Y) * (s.Y - p.Y) };
        }
        // Back to front, so nearer ones cover farther ones.
        _sprites.Sort((a, b) => b.Dist.CompareTo(a.Dist));

        double inv = 1 / (px * dy - dx * py);
        int half = Height / 2;
        foreach (var s in _sprites)
        {
            double sx = s.X - p.X, sy = s.Y - p.Y;
            double tx = inv * (dy * sx - dx * sy);
            double tz = inv * (-py * sx + px * sy);
            if (tz <= 0.1) continue;
            int screenX = (int)(Width / 2.0 * (1 + tx / tz));
            int size = (int)(Height / tz * s.Scale);
            // Sprites stand on the floor: a bigger one grows upward.
            int bottom = half + bob + (int)(Height / tz) / 2;
            int top = bottom - size;
            int left = screenX - size / 2;
            for (int x = Math.Max(0, left); x < Math.Min(Width, left + size); x++)
            {
                if (tz >= Depth[x]) continue;
                int u = Math.Clamp((x - left) * 64 / size, 0, 63);
                if (s.Flip) u = 63 - u;
                for (int y = Math.Max(0, top); y < Math.Min(Height, bottom); y++)
                {
                    int v = Math.Clamp((y - top) * 64 / size, 0, 63);
                    uint c = s.Pic[u, v];
                    if (c == 0) continue;
                    Pixels[y * Width + x] = (int)Shade(c, tz);
                }
            }
        }
    }

    /// <summary>The colour drawn at a point of the view.</summary>
    public uint At(int x, int y) => (uint)Pixels[y * Width + x];
}
