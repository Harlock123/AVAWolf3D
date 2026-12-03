using AVAWolf3D.Engine;

namespace AVAWolf3D.Render;

/// <summary>The castle's walls, doors and lift, five looks of three walls each.</summary>
public static partial class Art
{
    /// <summary>Squared stone: rows of blocks, every other row offset by half, each block its own shade, lit from above.</summary>
    private static Pix Blocks(uint stone, int salt, int rowH = 16, int blockW = 32, double vary = 0.18)
    {
        var p = new Pix();
        p.Fill((x, y) =>
        {
            int row = y / rowH, off = row % 2 * (blockW / 2);
            int bx = (x + off) % 64 / blockW, u = (x + off) % blockW, v = y % rowH;
            if (v == 0 || u == 0) return Mul(stone, 0.35);
            uint c = Mul(stone, 1 + (Noise(bx, row, salt) - 0.5) * vary * 2);
            c = Grain(c, x, y, salt + 3, 0.22);
            if (v == 1 || u == 1) return Mul(c, 1.25);
            if (v == rowH - 1 || u == blockW - 1) return Mul(c, 0.75);
            return c;
        });
        return p;
    }

    private static Pix Bricks(uint brick, int salt)
    {
        var p = new Pix();
        p.Fill((x, y) =>
        {
            int row = y / 8, off = row % 2 * 8;
            if (y % 8 == 0 || (x + off) % 16 == 0) return 0xFF6A6458;
            return Grain(Mul(brick, 0.85 + Noise((x + off) / 16, row, salt) * 0.3), x, y, salt + 1, 0.25);
        });
        return p;
    }

    private static Pix Planks()
    {
        var p = new Pix();
        p.Fill((x, y) =>
        {
            int plank = x / 16;
            double grain = Math.Sin((x + Smooth(x, y, 21 + plank, 8) * 12) * 0.9 + plank) * 0.5 + 0.5;
            uint c = Mix(0xFF6A3E20, 0xFF8A5530, grain * 0.6 + Noise(plank, 0, 3) * 0.4);
            if (x % 16 == 0) c = 0xFF2A1808;
            if (x % 16 == 1) c = Mul(c, 1.2);
            // A rail and a skirting board.
            if (y is >= 44) c = Mul(c, 0.72);
            if (y is 42 or 43) c = 0xFFB08050;
            if (y is 44) c = 0xFF2A1808;
            if (y is 6 or 7) c = 0xFF9A7048;
            return Grain(c, x, y, 2, 0.12);
        });
        return p;
    }

    private static Pix Plates(uint metal, int salt)
    {
        var p = new Pix();
        p.Fill((x, y) =>
        {
            uint c = Grain(metal, x, y, salt, 0.22);
            if (x % 32 == 0 || y % 32 == 0) return Mul(metal, 0.35);
            if (x % 32 == 1 || y % 32 == 1) return Mul(c, 1.3);
            if (x % 32 == 31 || y % 32 == 31) return Mul(c, 0.7);
            // Darker toward the bottom of each plate, and a streak or two of rust.
            c = Mul(c, 1.08 - (y % 32) / 32.0 * 0.25);
            double rust = Smooth(x, y, salt + 7, 4) * Smooth(x, 0, salt + 9, 4);
            if (rust > 0.55) c = Mix(c, 0xFF6A3A22, (rust - 0.55) * 1.2);
            return c;
        });
        foreach (int cx in new[] { 5, 27, 37, 59 })
            foreach (int cy in new[] { 5, 27, 37, 59 })
                p.Ball(cx, cy, 1.8, 1.8, Mul(metal, 1.6));
        return p;
    }

    // ───────────────────────────── the dressed walls ─────────────────────────────

    /// <summary>A cell: an opening in the stone, barred.</summary>
    private static Pix CellBars()
    {
        var p = Blocks(0xFF4E5E7C, 11);
        p.Rect(10, 8, 54, 64, 0xFF0A0C10);
        for (int y = 9; y < 64; y++)
            for (int x = 11; x < 53; x++)
                p.Set(x, y, Mix(0xFF0A0C10, 0xFF1A2028, (64 - y) / 80.0 + Smooth(x, y, 13, 8) * 0.3));
        p.Rect(8, 6, 56, 8, 0xFF2A3038);
        for (int bx = 14; bx < 54; bx += 7) p.Tube(bx, bx + 3, 8, 64, 0xFF5A6068);
        p.Tube(10, 54, 24, 27, 0xFF5A6068);
        p.Rect(10, 24, 54, 25, 0xFF8A9098);
        return p;
    }

    private static Pix Moss()
    {
        var p = Blocks(0xFF3E4A5E, 15);
        for (int y = 0; y < 64; y++)
            for (int x = 0; x < 64; x++)
            {
                double m = Smooth(x, y, 17, 8) * Smooth(x, y, 19, 4);
                if (m > 0.35) p.Set(x, y, Mix(p[x, y], 0xFF2A4A28, (m - 0.35) * 2));
                if (Noise(x, 0, 23) > 0.92 && y > 10) p.Set(x, y, Mul(p[x, y], 0.75));
            }
        return p;
    }

    /// <summary>A hanging banner: the castle's colours, a gold wolf's head on blue.</summary>
    private static Pix Banner()
    {
        var p = Blocks(0xFF7C7C7A, 31);
        p.Rect(14, 3, 50, 6, 0xFF2A2018);
        p.Ball(14, 4.5, 2.5, 2.5, 0xFFC09040);
        p.Ball(50, 4.5, 2.5, 2.5, 0xFFC09040);
        for (int y = 6; y < 60; y++)
        {
            // The bottom is cut in a V.
            int cut = y > 48 ? (y - 48) * 2 : 0;
            for (int x = 18; x < 46; x++)
            {
                if (Math.Abs(x - 31.5) < cut / 2.0 - 0.5 && y > 48) continue;
                double fold = Math.Sin(x * 0.55) * 0.12;
                bool edge = x is 18 or 19 or 44 or 45 || y is 6 or 7 || y > 48 && Math.Abs(Math.Abs(x - 31.5) - (cut / 2.0)) < 1.5;
                p.Set(x, y, edge ? Mul(0xFFE0B040, 1 + fold) : Grain(Mul(0xFF22346E, 1 + fold), x, y, 33, 0.12));
            }
        }
        WolfHead(p, 32, 26, 0xFFE0B040);
        return p;
    }

    /// <summary>The castle's emblem: a wolf's head, from the front.</summary>
    internal static void WolfHead(Pix p, double cx, double cy, uint gold)
    {
        for (int i = 0; i < 7; i++)
        {
            p.Line(cx - 7 + i * 0.4, cy - 4 - i * 1.3, cx - 3 - i * 0.1, cy - 4, 2, gold);
            p.Line(cx + 7 - i * 0.4, cy - 4 - i * 1.3, cx + 3 + i * 0.1, cy - 4, 2, gold);
        }
        p.Ball(cx, cy, 7, 6, gold, 0.3);
        for (int y = 0; y < 9; y++) p.Rect(cx - 4 + y * 0.45, cy + 3 + y, cx + 4 - y * 0.45, cy + 4 + y, gold);
        p.Rect(cx - 4, cy - 1, cx - 2, cy + 1, 0xFF101020);
        p.Rect(cx + 2, cy - 1, cx + 4, cy + 1, 0xFF101020);
        p.Rect(cx - 1, cy + 9, cx + 1, cy + 11, 0xFF101020);
    }

    /// <summary>Stone with a torch burning in an iron sconce.</summary>
    private static Pix Torch()
    {
        var p = Blocks(0xFF6A665E, 37);
        for (int y = 0; y < 40; y++)
            for (int x = 14; x < 50; x++)
            {
                double d = Math.Sqrt((x - 32) * (x - 32) + (y - 18) * (y - 18));
                if (d < 18) p.Set(x, y, Mix(p[x, y], 0xFFFFC060, (1 - d / 18) * 0.45));
            }
        p.Rect(28, 30, 36, 34, 0xFF202020);
        p.Rect(31, 34, 33, 44, 0xFF202020);
        p.Rect(29, 20, 35, 31, 0xFF5A3A1A);
        p.Ball(32, 16, 5, 8, 0xFFFF8A20, 0.2);
        p.Ball(32, 17, 3, 5, 0xFFFFE070, 0.1);
        return p;
    }

    /// <summary>A portrait of the Baron, in a gilt frame.</summary>
    private static Pix Portrait()
    {
        var p = Planks();
        p.Rect(14, 9, 50, 41, 0xFFC09040);
        p.Rect(15, 10, 49, 40, 0xFF8A6020);
        p.Rect(17, 12, 47, 38, 0xFF1E1A14);
        for (int y = 12; y < 38; y++)
            for (int x = 17; x < 47; x++) p.Set(x, y, Grain(Mix(0xFF2A2418, 0xFF4A3A22, (x - 17) / 40.0), x, y, 41, 0.2));
        // Shoulders in a dark coat with a gold collar, the head above.
        p.Ball(32, 40, 13, 9, 0xFF1A1E2A);
        p.Rect(28, 31, 36, 34, 0xFFC09040);
        p.Ball(32, 24, 5.5, 7, 0xFFD8B090);
        p.Ball(32, 18.5, 6, 3, 0xFFB0B0B0);
        p.Rect(29, 23, 31, 24, 0xFF101010);
        p.Rect(33, 23, 35, 24, 0xFF101010);
        p.Line(28, 28, 36, 28, 1.5, 0xFFA0A0A0);
        p.Disc(34, 23.5, 2, 0);
        p.Rect(33, 23, 36, 24, 0xFFC0C0C0);
        return p;
    }

    private static Pix Books()
    {
        var p = new Pix();
        p.Fill((x, y) => Grain(0xFF3A2414, x, y, 43, 0.2));
        uint[] spines = [0xFF7A2020, 0xFF20406A, 0xFF2A5A2A, 0xFF8A6A30, 0xFF5A2A5A, 0xFF6A4A2A, 0xFF303030];
        for (int shelf = 0; shelf < 4; shelf++)
        {
            int top = shelf * 16 + 2, bottom = shelf * 16 + 14;
            int x = 2;
            int i = shelf * 5;
            while (x < 62)
            {
                int bw = 2 + (int)(Noise(i, shelf, 47) * 4);
                int bh = 8 + (int)(Noise(i, shelf, 49) * 4);
                uint c = spines[(int)(Noise(i, shelf, 51) * spines.Length) % spines.Length];
                p.Tube(x, Math.Min(62, x + bw), bottom - bh, bottom, c);
                if (bw > 3) p.Rect(x + 1, bottom - bh + 2, x + bw - 1, bottom - bh + 3, 0xFFC0A050);
                x += bw + 1;
                i++;
            }
            p.Rect(0, bottom, 64, bottom + 2, 0xFF5A3A1A);
            p.Rect(0, top - 2, 64, top, 0xFF1A0E06);
        }
        p.Rect(0, 0, 2, 64, 0xFF5A3A1A);
        p.Rect(62, 0, 64, 64, 0xFF5A3A1A);
        return p;
    }

    /// <summary>Brick with a painted shield: blue and white, a gold chevron.</summary>
    private static Pix Shield()
    {
        var p = Bricks(0xFF8A3A2A, 53);
        for (int y = 12; y < 52; y++)
        {
            double half = y < 34 ? 15 : 15 * Math.Sqrt(Math.Max(0, 1 - (y - 34) / 18.0 * ((y - 34) / 18.0)));
            for (int x = (int)(32 - half); x < 32 + half; x++)
            {
                bool rim = Math.Abs(x - 32) > half - 2 || y < 14;
                uint c = rim ? 0xFFD0A040 : (x < 32) ^ (y < 32) ? 0xFF22407A : 0xFFE0E0D8;
                // The chevron.
                double cy = 38 - Math.Abs(x - 32) * 0.9;
                if (!rim && y > cy - 3 && y < cy + 3) c = 0xFFE0B040;
                p.Set(x, y, Grain(c, x, y, 55, 0.1));
            }
        }
        return p;
    }

    private static Pix Plaster()
    {
        var p = new Pix();
        p.Fill((x, y) =>
        {
            double patch = Smooth(x, y, 61, 16);
            if (patch > 0.68)
            {
                int row = y / 8, off = row % 2 * 8;
                return y % 8 == 0 || (x + off) % 16 == 0 ? 0xFF5A544A : Grain(0xFF7A3428, x, y, 63, 0.25);
            }
            uint c = Grain(0xFFC8C0AC, x, y, 65, 0.12);
            if (Math.Abs(Smooth(x, y, 67, 8) - 0.5) < 0.012) c = Mul(c, 0.7);
            return c;
        });
        return p;
    }

    private static Pix Rack()
    {
        var p = Plates(0xFF3E5068, 71);
        p.Rect(4, 10, 60, 14, 0xFF5A3A1A);
        p.Rect(4, 50, 60, 54, 0xFF5A3A1A);
        foreach (int x in new[] { 12, 24, 36, 48 })
        {
            p.Rect(x - 1, 6, x + 2, 40, 0xFF202226);
            p.Rect(x - 3, 38, x + 4, 58, 0xFF6A4020);
            p.Rect(x - 3, 38, x - 1, 58, 0xFF8A5A30);
            p.Rect(x + 2, 28, x + 4, 32, 0xFF2A2A2E);
        }
        return p;
    }

    private static Pix Grille()
    {
        var p = Plates(0xFF34445A, 75);
        p.Rect(10, 12, 54, 52, 0xFF14161A);
        for (int y = 14; y < 50; y += 6)
            for (int x = 12; x < 52; x++)
                p.Set(x, y, 0xFF6A7078);
        for (int x = 12; x < 52; x += 8) p.Rect(x, 12, x + 1, 52, 0xFF5A6068);
        return p;
    }

    // ───────────────────────────── doors and the lift ─────────────────────────────

    /// <summary>An oak door with iron bands; a key door has its lock plate and bands in the key's metal.</summary>
    private static Pix DoorArt(uint metal, bool keyed)
    {
        var p = new Pix();
        p.Fill((x, y) =>
        {
            int plank = x / 11;
            double grain = Math.Sin((y * 0.2 + Smooth(x, y, 81 + plank, 8) * 6) + plank) * 0.5 + 0.5;
            uint c = Mix(0xFF5A3418, 0xFF7A4A24, grain * 0.5 + Noise(plank, 1, 83) * 0.5);
            if (x % 11 == 0) c = 0xFF2A1808;
            return Grain(c, x, y, 85, 0.12);
        });
        foreach (int by in new[] { 10, 48 })
        {
            p.Rect(0, by, 64, by + 5, Mul(metal, 0.8));
            p.Rect(0, by, 64, by + 1, Mul(metal, 1.3));
            for (int x = 4; x < 64; x += 12) p.Ball(x, by + 2.5, 1.5, 1.5, Mul(metal, 1.5));
        }
        if (keyed)
        {
            p.Rect(44, 22, 58, 42, Mul(metal, 0.6));
            p.Rect(45, 23, 57, 41, metal);
            p.Rect(45, 23, 57, 24, Mul(metal, 1.4));
            p.Disc(51, 30, 2.2, 0xFF101010);
            p.Rect(50, 30, 52, 36, 0xFF101010);
        }
        else
        {
            p.Ball(52, 32, 3, 3, 0xFF3A3A3A);
            p.Disc(52, 38, 4, 0);
            for (int a = 0; a < 24; a++) p.Set((int)(52 + Math.Cos(a * 0.26) * 4), (int)(38 + Math.Sin(a * 0.26) * 4), 0xFF5A5A5A);
        }
        return p;
    }

    private static Pix LiftArt()
    {
        var p = Plates(0xFF5A6068, 91);
        p.Rect(18, 14, 46, 54, 0xFF202428);
        p.Rect(20, 16, 44, 52, 0xFF3A4048);
        // The lever, up, with a red knob, and the lit arrow above it.
        p.Rect(30, 26, 34, 46, 0xFF101214);
        p.Line(32, 40, 38, 24, 3, 0xFFB0B4B8);
        p.Ball(38, 23, 3.5, 3.5, 0xFFE02020);
        for (int i = 0; i < 5; i++) p.Rect(32 - i, 4 + i, 33 + i, 5 + i, 0xFF50FF60);
        p.Rect(22, 48, 42, 50, 0xFFC09040);
        return p;
    }

    // ───────────────────────────── the sets ─────────────────────────────

    private static readonly Dictionary<(Look, Cell), Pix> WallCache = [];

    public static Pix Wall(Look look, Cell cell)
    {
        lock (Gate)
        {
            if (WallCache.TryGetValue((look, cell), out var p)) return p;
            p = cell switch
            {
                Cell.Door => DoorArt(0xFF4A4E56, false),
                Cell.GoldDoor => DoorArt(0xFFD0A030, true),
                Cell.SilverDoor => DoorArt(0xFFB8BEC8, true),
                Cell.Lift => LiftArt(),
                Cell.Feature => look switch
                {
                    Look.Dungeon => CellBars(), Look.Stone => Banner(), Look.Wood => Portrait(), Look.Brick => Shield(), _ => Rack(),
                },
                Cell.Alt => look switch
                {
                    Look.Dungeon => Moss(), Look.Stone => Torch(), Look.Wood => Books(), Look.Brick => Plaster(), _ => Grille(),
                },
                _ => look switch
                {
                    Look.Dungeon => Blocks(0xFF4E5E7C, 1), Look.Stone => Blocks(0xFF7C7C7A, 3), Look.Wood => Planks(),
                    Look.Brick => Bricks(0xFF8A3A2A, 5), _ => Plates(0xFF3E5068, 7),
                },
            };
            return WallCache[(look, cell)] = p;
        }
    }

    /// <summary>The flat colours of a floor's ceiling and floor.</summary>
    public static (uint Ceiling, uint Floor) Flats(Look look) => look switch
    {
        Look.Dungeon => (0xFF262C38, 0xFF3C3C3E),
        Look.Stone => (0xFF3E3E3E, 0xFF6A6864),
        Look.Wood => (0xFF3A3028, 0xFF5A2C28),
        Look.Brick => (0xFF363232, 0xFF5E5852),
        _ => (0xFF2C3036, 0xFF464A50),
    };
}
