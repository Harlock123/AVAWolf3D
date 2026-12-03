using AVAWolf3D.Engine;

namespace AVAWolf3D.Render;

/// <summary>The things lying about and the castle's garrison.</summary>
public static partial class Art
{
    private static readonly Lock Gate = new();

    // ───────────────────────────── things ─────────────────────────────

    private static Pix ThingArt(ThingKind k)
    {
        var p = new Pix();
        switch (k)
        {
            case ThingKind.Food:
                p.Ball(32, 59, 15, 4.5, 0xFFE8E8E0, 0.2);
                p.Ball(32, 58, 11, 3, 0xFFD0D0C8, 0.1);
                p.Ball(30, 54, 7, 5, 0xFF8A4A20);
                p.Ball(30, 53, 4, 2.5, 0xFFB06A30);
                foreach (var (x, y) in new[] { (39, 57), (41, 58), (38, 59), (24, 58) }) p.Ball(x, y, 1.6, 1.4, 0xFF4AA030);
                break;
            case ThingKind.FirstAid:
                p.Rect(19, 45, 45, 63, 0xFF202020);
                p.Rect(20, 46, 44, 62, 0xFFE8E8E8);
                p.Rect(20, 46, 44, 48, 0xFFFFFFFF);
                p.Rect(29, 49, 35, 60, 0xFFD02020);
                p.Rect(24, 52, 40, 57, 0xFFD02020);
                break;
            case ThingKind.Clip:
                p.Rect(24, 48, 40, 63, 0xFF1A1A1C);
                p.Rect(25, 49, 39, 62, 0xFF3A3C40);
                p.Rect(25, 49, 39, 50, 0xFF6A6C70);
                for (int i = 0; i < 3; i++) { p.Rect(27 + i * 4, 44, 30 + i * 4, 49, 0xFFC09040); p.Rect(27 + i * 4, 43, 30 + i * 4, 45, 0xFFA06A30); }
                break;
            case ThingKind.MachineGun:
                p.Rect(10, 52, 46, 56, 0xFF2A2C30);
                p.Rect(10, 52, 46, 53, 0xFF6A6C70);
                p.Rect(46, 51, 58, 57, 0xFF5A3A1A);
                p.Rect(28, 56, 32, 63, 0xFF1A1A1C);
                p.Rect(38, 56, 41, 61, 0xFF2A2C30);
                for (int x = 12; x < 26; x += 3) p.Rect(x, 52, x + 1, 56, 0xFF101010);
                break;
            case ThingKind.RotaryGun:
                for (int i = 0; i < 4; i++) p.Tube(6, 44, 48 + i * 2.5, 50.5 + i * 2.5, 0xFF4A4C52);
                p.Rect(6, 47, 9, 59, 0xFF2A2C30);
                p.Rect(20, 47, 23, 59, 0xFF2A2C30);
                p.Tube(40, 56, 46, 60, 0xFF3A3C42);
                p.Rect(46, 58, 50, 63, 0xFF5A3A1A);
                p.Rect(52, 44, 55, 47, 0xFFD0A030);
                break;
            case ThingKind.Medal:
                for (int x = 26; x < 38; x++) p.Rect(x, 22, x + 1, 40, (x / 3) % 2 == 0 ? 0xFF2040A0u : 0xFFE8E8E8u);
                p.Ball(32, 48, 10, 10, 0xFFE0B040, 0.4);
                for (int i = 0; i < 5; i++)
                {
                    double a = -Math.PI / 2 + i * Math.Tau / 5;
                    p.Line(32, 48, 32 + Math.Cos(a) * 9, 48 + Math.Sin(a) * 9, 3, 0xFFFFE070);
                }
                p.Disc(32, 48, 3, 0xFFB08020);
                break;
            case ThingKind.Candlestick:
                p.Ball(32, 61, 8, 2.5, 0xFFB8BCC4);
                p.Tube(30, 34, 40, 61, 0xFFB8BCC4);
                p.Ball(32, 46, 4, 1.8, 0xFFD0D4DC);
                p.Ball(32, 40, 6, 2, 0xFFD0D4DC);
                p.Tube(30, 34, 28, 40, 0xFFF0E8D0);
                p.Ball(32, 25, 1.8, 3.5, 0xFFFFC040, 0.1);
                break;
            case ThingKind.Goblet:
                p.Ball(32, 61, 8, 2.5, 0xFFD0A030);
                p.Tube(30, 34, 48, 61, 0xFFD0A030);
                for (int y = 34; y < 49; y++)
                {
                    double half = 9 - (y - 34) * 0.45;
                    p.Tube(32 - half, 32 + half, y, y + 1, 0xFFE0B040);
                }
                p.Ball(32, 34, 9, 2, 0xFF8A5A10);
                p.Disc(32, 42, 2, 0xFFD02040);
                break;
            case ThingKind.Casket:
                p.Rect(16, 44, 48, 63, 0xFF3A2010);
                p.Rect(17, 45, 47, 62, 0xFF6A3A1A);
                p.Rect(16, 44, 48, 47, 0xFFD0A030);
                p.Rect(16, 52, 48, 54, 0xFFD0A030);
                p.Rect(30, 52, 34, 58, 0xFFE0B040);
                foreach (var (x, y, c) in new[] { (21, 42, 0xFFE02040u), (27, 41, 0xFF30C060u), (33, 42, 0xFF4080F0u), (39, 41, 0xFFE0E0FFu), (44, 42, 0xFFE02040u) })
                    p.Ball(x, y, 2.5, 2.5, c, 0.6);
                break;
            case ThingKind.Crown:
                p.Rect(18, 50, 46, 60, 0xFFC09030);
                p.Rect(18, 50, 46, 52, 0xFFFFE080);
                for (int i = 0; i < 5; i++)
                {
                    double x = 19 + i * 6.5;
                    for (int y = 0; y < 12; y++) p.Rect(x + y * 0.15, 50 - y, x + 3 - y * 0.15, 51 - y, 0xFFE0B040);
                    p.Ball(x + 1.5, 37, 2, 2, 0xFFFFE080);
                }
                p.Ball(25, 55, 2, 2, 0xFFE02040);
                p.Ball(32, 55, 2.5, 2.5, 0xFF4080F0);
                p.Ball(39, 55, 2, 2, 0xFF30C060);
                break;
            case ThingKind.GoldKey or ThingKind.SilverKey:
            {
                uint c = k == ThingKind.GoldKey ? 0xFFE0B040u : 0xFFD0D4DCu;
                p.Ball(24, 54, 6, 6, c);
                p.Disc(24, 54, 2.5, 0);
                p.Rect(29, 52, 46, 56, c);
                p.Rect(40, 56, 43, 61, c);
                p.Rect(35, 56, 38, 60, c);
                break;
            }
            case ThingKind.Pillar:
                p.Tube(20, 44, 8, 58, 0xFF8A8884);
                for (int x = 22; x < 44; x += 5) p.Rect(x, 10, x + 1, 56, 0xFF5A5854);
                p.Tube(16, 48, 2, 8, 0xFF9A9894);
                p.Tube(14, 50, 0, 3, 0xFF7A7874);
                p.Tube(16, 48, 58, 64, 0xFF9A9894);
                break;
            case ThingKind.Table:
                // A table with a chair either side.
                foreach (int cx in new[] { 8, 56 })
                {
                    p.Rect(cx - 4, 30, cx - 2, 64, 0xFF4A2A10);
                    p.Rect(cx - 5, 46, cx + 5, 49, 0xFF6A3A18);
                    p.Rect(cx + 2, 49, cx + 4, 64, 0xFF4A2A10);
                }
                p.Rect(10, 38, 54, 43, 0xFF7A4A20);
                p.Rect(10, 38, 54, 39, 0xFFA06A38);
                p.Rect(14, 43, 17, 64, 0xFF4A2A10);
                p.Rect(47, 43, 50, 64, 0xFF4A2A10);
                p.Ball(26, 37, 4, 1.5, 0xFFE0E0D8);
                p.Tube(37, 40, 31, 38, 0xFFC0C4CC);
                break;
            case ThingKind.Armour:
            {
                uint steel = 0xFF9AA0A8;
                p.Rect(20, 60, 44, 64, 0xFF3A3A3A);
                p.Tube(25, 31, 42, 61, Mul(steel, 0.9));
                p.Tube(33, 39, 42, 61, Mul(steel, 0.9));
                p.Ball(32, 32, 10, 11, steel);
                p.Rect(22, 40, 42, 43, Mul(steel, 0.6));
                p.Ball(21, 23, 5, 4, steel);
                p.Ball(43, 23, 5, 4, steel);
                p.Tube(17, 22, 24, 42, Mul(steel, 0.85));
                p.Tube(42, 47, 24, 42, Mul(steel, 0.85));
                p.Ball(32, 13, 6, 7, steel);
                p.Rect(28, 12, 36, 14, 0xFF101010);
                p.Line(32, 6, 32, 2, 2, 0xFFC02020);
                // A halberd.
                p.Rect(48, 2, 50, 62, 0xFF5A3A1A);
                p.Line(50, 6, 56, 10, 3, 0xFFC0C4CC);
                p.Line(56, 10, 50, 14, 3, 0xFFC0C4CC);
                break;
            }
            case ThingKind.Barrel:
                p.Tube(20, 44, 34, 63, 0xFF7A4A20);
                for (int x = 20; x < 44; x += 4) p.Rect(x, 34, x + 1, 63, 0xFF4A2A10);
                foreach (int y in new[] { 37, 48, 59 }) p.Tube(19, 45, y, y + 2, 0xFF4A4A50);
                p.Ball(32, 34, 12, 2.5, 0xFF5A3418, 0.1);
                break;
            case ThingKind.Plant:
                p.Tube(24, 40, 48, 63, 0xFFB0603A);
                p.Rect(22, 46, 42, 49, 0xFF8A4A2A);
                foreach (var (x, y, r) in new[] { (32, 30, 9.0), (24, 36, 7.0), (40, 36, 7.0), (28, 24, 6.0), (37, 23, 6.0), (32, 40, 7.0) })
                    p.Ball(x, y, r, r * 0.9, 0xFF3A7A30, 0.6);
                break;
            case ThingKind.Lamp:
                p.Rect(31, 0, 33, 8, 0xFF202020);
                p.Ball(32, 10, 9, 2.5, 0xFF8A7030);
                foreach (int x in new[] { 24, 32, 40 })
                {
                    p.Rect(x - 1, 8, x + 1, 12, 0xFFF0E8D0);
                    p.Ball(x, 6, 1.5, 2.5, 0xFFFFD050, 0.1);
                }
                break;
            case ThingKind.Bones:
                p.Line(16, 61, 34, 58, 2.5, 0xFFE0D8C0);
                p.Line(30, 62, 46, 60, 2.5, 0xFFD0C8B0);
                p.Line(20, 57, 26, 62, 2, 0xFFE0D8C0);
                p.Ball(42, 56, 5, 4.5, 0xFFE8E0C8);
                p.Rect(39, 55, 41, 57, 0xFF202020);
                p.Rect(43, 55, 45, 57, 0xFF202020);
                break;
            case ThingKind.Puddle:
                p.Ball(32, 61, 18, 2.5, 0xFF1A2430, 0);
                p.Ball(28, 61, 8, 1, 0xFF3A4A5A, 0);
                break;
        }
        return p;
    }

    // ───────────────────────────── the garrison ─────────────────────────────

    /// <summary>
    /// The frames of a guard, in this order: stand, walk, walk, aim, fire, pain, falling, dead (all from the front),
    /// then stand and walk from behind, then stand and walk from the side (facing right; flip it for left).
    /// </summary>
    public const int Stand = 0, WalkA = 1, WalkB = 2, Aim = 3, Shoot = 4, Pain = 5, Falling = 6, Dead = 7;
    public const int BackStand = 8, BackA = 9, BackB = 10, SideStand = 11, SideA = 12, SideB = 13;

    private enum Hat { Helmet, Cap, Peaked }
    private enum Gun { Rifle, Smg, Pistol }
    private sealed record Kit(uint Coat, uint Legs, uint Head, uint Trim, Hat Hat, Gun Gun);

    private const uint Skin = 0xFFD8A888, Boots = 0xFF1A1610, Wood = 0xFF6A4020, Metal = 0xFF2A2C30;

    private static Kit KitOf(EnemyKind k) => k switch
    {
        EnemyKind.IronGuard => new(0xFF2C2E34, 0xFF222428, 0xFF1A1C20, 0xFFB0B4BC, Hat.Helmet, Gun.Smg),
        EnemyKind.Officer => new(0xFFD8D4C8, 0xFF3A3A40, 0xFFD8D4C8, 0xFFD0A030, Hat.Peaked, Gun.Pistol),
        _ => new(0xFF7E8284, 0xFF5A5E60, 0xFF60686A, 0xFFC0B070, Hat.Helmet, Gun.Rifle),
    };

    private static void Coat(Pix p, Kit k, double cx, double halfTop, int y0, int y1, double light)
    {
        for (int y = y0; y < y1; y++)
        {
            double half = halfTop + (y > 38 ? (y - 38) * 0.35 : 0);
            for (int x = (int)(cx - half); x < cx + half; x++)
            {
                double u = (x + 0.5 - cx) / half;
                p.Set(x, y, Mul(k.Coat, 0.62 + 0.5 * Math.Cos(u * 1.3 + light)));
            }
        }
    }

    private static void HatOn(Pix p, Kit k, double cx, bool side)
    {
        switch (k.Hat)
        {
            case Hat.Helmet when side:
                // From the side: the dome, a short peak in front, and the skirt flaring down behind.
                p.Ball(cx - 1, 11, 7, 5.5, k.Head);
                p.Rect(cx - 8, 11, cx - 4, 18, Mul(k.Head, 0.85));
                p.Rect(cx - 9, 16, cx - 5, 19, Mul(k.Head, 0.7));
                p.Rect(cx + 3, 13, cx + 8, 14, Mul(k.Head, 0.75));
                break;
            case Hat.Helmet:
                p.Ball(cx, 11, 7.5, 5.5, k.Head);
                p.Rect(cx - 8, 12, cx + 8, 14, Mul(k.Head, 0.75));
                p.Rect(cx - 9, 13, cx - 6, 17, Mul(k.Head, 0.8));
                p.Rect(cx + 6, 13, cx + 9, 17, Mul(k.Head, 0.8));
                break;
            case Hat.Cap:
                p.Rect(cx - 6, 7, cx + 6, 12, k.Head);
                p.Rect(cx - 6, 12, cx + (side ? 10 : 6), 13, 0xFF101010);
                break;
            case Hat.Peaked:
                p.Ball(cx, 8, 8, 3.5, k.Head);
                p.Rect(cx - 6, 9, cx + 6, 12, 0xFF2A2A30);
                p.Rect(cx - 1, 9, cx + 1, 11, k.Trim);
                p.Rect(cx - 6, 12, cx + (side ? 10 : 6), 13, 0xFF101010);
                break;
        }
    }

    private static Pix SoldierFront(Kit k, int frame)
    {
        var p = new Pix();
        int la = frame == WalkA ? 3 : 0, lb = frame == WalkB ? 3 : 0;
        p.Tube(25, 31, 44, 62 - la, k.Legs);
        p.Tube(33, 39, 44, 62 - lb, k.Legs);
        p.Rect(24, 60 - la, 31, 64 - la, Boots);
        p.Rect(33, 60 - lb, 40, 64 - lb, Boots);
        Coat(p, k, 32, 9, 22, 48, 0.3);
        p.Rect(23, 38, 41, 40, 0xFF2A2018);
        p.Rect(30, 38, 34, 40, k.Trim);
        p.Rect(31, 27, 33, 29, k.Trim);
        p.Rect(31, 32, 33, 34, k.Trim);
        p.Rect(28, 21, 36, 23, Mul(k.Coat, 0.8));
        p.Rect(30, 18, 34, 22, Mul(Skin, 0.85));
        p.Ball(32, 15, 5.5, 6, Skin);
        p.Rect(29, 15, 31, 16, 0xFF201810);
        p.Rect(33, 15, 35, 16, 0xFF201810);
        p.Rect(31, 19, 34, 20, 0xFF8A5040);
        HatOn(p, k, 32, false);
        if (frame is Aim or Shoot)
        {
            // Gun up and pointed at you.
            p.Line(22, 25, 30, 33, 5, Mul(k.Coat, 0.85));
            p.Line(42, 25, 34, 33, 5, Mul(k.Coat, 0.85));
            p.Ball(32, 35, 3.5, 3, Skin);
            double r = k.Gun == Gun.Pistol ? 2.5 : 4;
            p.Disc(32, 32, r, Metal);
            p.Disc(32, 32, r * 0.5, 0xFF050505);
            if (frame == Shoot) Flash(p, 32, 32, k.Gun == Gun.Smg ? 11 : 9);
        }
        else
        {
            p.Tube(18, 23, 23, 42, Mul(k.Coat, 0.9));
            p.Tube(41, 46, 23, 42, Mul(k.Coat, 0.9));
            p.Ball(20.5, 43, 2.5, 2.5, Skin);
            p.Ball(43.5, 43, 2.5, 2.5, Skin);
            switch (k.Gun)
            {
                case Gun.Rifle:
                    p.Line(19, 47, 45, 22, 3, Wood);
                    p.Line(33, 34, 45, 22, 2, Metal);
                    break;
                case Gun.Smg:
                    p.Line(22, 42, 40, 30, 3, Metal);
                    p.Rect(30, 36, 33, 44, Metal);
                    break;
                default:
                    p.Rect(43, 43, 46, 48, Metal);
                    break;
            }
        }
        return frame == Pain ? p.Tint(0xFFFFFFFF, 0.35) : p;
    }

    private static Pix SoldierBack(Kit k, int frame)
    {
        var p = new Pix();
        int la = frame == BackA ? 3 : 0, lb = frame == BackB ? 3 : 0;
        p.Tube(25, 31, 44, 62 - la, k.Legs);
        p.Tube(33, 39, 44, 62 - lb, k.Legs);
        p.Rect(24, 60 - la, 31, 64 - la, Boots);
        p.Rect(33, 60 - lb, 40, 64 - lb, Boots);
        Coat(p, k, 32, 9, 22, 48, -0.3);
        p.Rect(23, 38, 41, 40, 0xFF2A2018);
        p.Rect(31, 24, 33, 38, Mul(k.Coat, 0.7));
        p.Tube(18, 23, 23, 42, Mul(k.Coat, 0.85));
        p.Tube(41, 46, 23, 42, Mul(k.Coat, 0.85));
        p.Ball(20.5, 43, 2.5, 2.5, Skin);
        p.Ball(43.5, 43, 2.5, 2.5, Skin);
        p.Rect(30, 18, 34, 22, Mul(Skin, 0.8));
        p.Ball(32, 15, 5.5, 6, 0xFF4A3420);
        HatOn(p, k, 32, false);
        // Slung across the back.
        if (k.Gun == Gun.Rifle) { p.Line(24, 22, 40, 46, 1.5, 0xFF2A2018); p.Line(40, 16, 26, 44, 3, Wood); p.Line(40, 16, 35, 26, 2, Metal); }
        else if (k.Gun == Gun.Smg) { p.Line(24, 22, 40, 44, 1.5, 0xFF2A2018); p.Line(36, 30, 42, 44, 3, Metal); }
        return p;
    }

    private static Pix SoldierSide(Kit k, int frame)
    {
        var p = new Pix();
        uint far = Mul(k.Legs, 0.7);
        (double front, double back) = frame switch { SideA => (39.0, 25.0), SideB => (25.0, 39.0), _ => (33.0, 31.0) };
        p.Line(32, 45, back, 61, 5, far);
        p.Rect(back - 3, 60, back + 4, 64, Boots);
        p.Line(32, 45, front, 61, 5, k.Legs);
        p.Rect(front - 3, 60, front + 5, 64, Boots);
        for (int y = 22; y < 48; y++)
        {
            double back0 = 26 - (y > 38 ? (y - 38) * 0.5 : 0), front0 = 38 + (y > 40 ? (y - 40) * 0.15 : 0);
            for (int x = (int)back0; x < front0; x++)
            {
                double u = (x - back0) / (front0 - back0);
                p.Set(x, y, Mul(k.Coat, 0.6 + 0.55 * u));
            }
        }
        p.Rect(26, 38, 39, 40, 0xFF2A2018);
        p.Rect(31, 18, 35, 22, Mul(Skin, 0.85));
        p.Ball(33, 15, 5, 6, Skin);
        p.Rect(28, 10, 32, 19, 0xFF4A3420);
        p.Rect(37, 15, 40, 17, Skin);
        p.Rect(35, 13, 37, 14, 0xFF201810);
        HatOn(p, k, 33, true);
        // Held at the port as he walks.
        p.Tube(31, 36, 23, 35, Mul(k.Coat, 0.95));
        switch (k.Gun)
        {
            case Gun.Rifle:
                p.Line(22, 37, 34, 35, 4, Wood);
                p.Line(34, 35, 54, 31, 2.5, Metal);
                break;
            case Gun.Smg:
                p.Line(28, 37, 48, 34, 3, Metal);
                p.Rect(37, 36, 40, 43, Metal);
                break;
            default:
                p.Rect(38, 36, 42, 39, Metal);
                break;
        }
        p.Ball(38, 37, 2.5, 2.5, Skin);
        return p;
    }

    private static Pix SoldierDown(Kit k, bool falling)
    {
        var p = new Pix();
        if (falling)
        {
            // On his knees, toppling.
            p.Rect(20, 56, 44, 63, k.Legs);
            p.Rect(18, 61, 26, 64, Boots);
            Coat(p, k, 31, 9, 34, 58, 0.3);
            p.Ball(28, 30, 5.5, 5.5, Skin);
            p.Ball(27, 26, 7, 4.5, k.Head);
            p.Line(38, 40, 48, 50, 4, Mul(k.Coat, 0.85));
            return p;
        }
        p.Ball(34, 61, 20, 3, 0xFF6A0A08, 0);
        p.Rect(16, 54, 44, 61, Mul(k.Coat, 0.9));
        p.Rect(16, 54, 44, 56, k.Coat);
        p.Rect(44, 55, 56, 60, k.Legs);
        p.Rect(55, 54, 59, 61, Boots);
        p.Ball(11, 57, 5, 4.5, Skin);
        p.Ball(8, 56, 4, 5, k.Head);
        p.Line(20, 62, 36, 60, 2, Metal);
        return p;
    }

    private static Pix HoundFront(int frame)
    {
        var p = new Pix();
        uint fur = 0xFF7A6248, dark = 0xFF3A2A1C;
        int a = frame == WalkA ? 3 : 0, b = frame == WalkB ? 3 : 0;
        foreach (var (x, lift) in new[] { (22, a), (28, b), (36, a), (42, b) })
        {
            p.Tube(x - 2, x + 2, 48, 63 - lift, Mul(fur, 0.8));
            p.Rect(x - 3, 61 - lift, x + 3, 64 - lift, dark);
        }
        p.Ball(32, 48, 14, 8, fur);
        p.Line(25, 34, 22, 25, 3, dark);
        p.Line(39, 34, 42, 25, 3, dark);
        p.Ball(32, 38, 9, 8, Mul(fur, 1.1));
        p.Ball(32, 44, 5, 4, Mul(fur, 1.3));
        p.Disc(28, 36, 1.8, 0xFFFFC020);
        p.Disc(36, 36, 1.8, 0xFFFFC020);
        p.Ball(32, 42, 2, 1.5, 0xFF101010);
        bool bite = frame is Aim or Shoot;
        p.Rect(28, 45, 36, bite ? 51 : 47, 0xFF300808);
        if (bite)
        {
            for (int i = 0; i < 3; i++) p.Rect(28 + i * 3, 45, 30 + i * 3, 47, 0xFFF0F0E0);
            p.Rect(30, 49, 34, 51, 0xFFD04050);
        }
        return frame == Pain ? p.Tint(0xFFFFFFFF, 0.35) : p;
    }

    private static Pix HoundSide(int frame, bool back)
    {
        var p = new Pix();
        uint fur = 0xFF7A6248, dark = 0xFF3A2A1C;
        if (back)
        {
            int a = frame == BackA ? 3 : 0, b = frame == BackB ? 3 : 0;
            foreach (var (x, lift) in new[] { (24, a), (29, b), (35, a), (40, b) })
            {
                p.Tube(x - 2, x + 2, 48, 63 - lift, Mul(fur, 0.75));
                p.Rect(x - 3, 61 - lift, x + 3, 64 - lift, dark);
            }
            p.Ball(32, 38, 6, 5, Mul(fur, 0.8));
            p.Line(28, 36, 26, 30, 3, dark);
            p.Line(36, 36, 38, 30, 3, dark);
            p.Ball(32, 46, 12, 9, fur);
            p.Line(32, 40, 35, 30, 3, Mul(fur, 0.9));
            return p;
        }
        double s = frame == SideA ? 4 : frame == SideB ? -4 : 0;
        foreach (var (hip, swing, shade) in new[] { (42.0, s, 0.7), (44.0, -s, 0.9), (19.0, -s, 0.7), (21.0, s, 0.9) })
        {
            p.Line(hip, 48, hip + swing, 61, 3, Mul(fur, shade));
            p.Rect(hip + swing - 2, 61, hip + swing + 3, 64, dark);
        }
        p.Ball(30, 46, 16, 7, fur);
        p.Line(15, 43, 7, 36, 3, Mul(fur, 0.9));
        p.Ball(49, 39, 7, 6, Mul(fur, 1.1));
        p.Rect(52, 39, 60, 44, Mul(fur, 1.2));
        p.Rect(58, 39, 61, 41, 0xFF101010);
        p.Line(46, 34, 44, 27, 3, dark);
        p.Disc(52, 37, 1.5, 0xFFFFC020);
        return p;
    }

    private static Pix HoundDown(bool falling)
    {
        var p = new Pix();
        uint fur = 0xFF7A6248;
        if (falling)
        {
            p.Ball(32, 50, 14, 9, fur);
            p.Ball(44, 40, 7, 6, fur);
            p.Line(22, 56, 16, 62, 3, fur);
            return p;
        }
        p.Ball(32, 62, 18, 2.5, 0xFF6A0A08, 0);
        p.Ball(30, 58, 15, 5, fur);
        p.Ball(48, 57, 6, 4.5, fur);
        foreach (int x in new[] { 22, 27, 34, 38 }) p.Line(x, 55, x + 2, 49, 2.5, Mul(fur, 0.8));
        return p;
    }

    private static Pix BaronArt(int frame)
    {
        var p = new Pix();
        uint steel = 0xFF8A9098, cloak = 0xFF6A1A1A, gold = 0xFFD0A030;
        if (frame == Dead)
        {
            p.Ball(32, 61, 26, 3, 0xFF6A0A08, 0);
            p.Ball(30, 56, 22, 6, cloak);
            p.Ball(34, 54, 14, 5, steel);
            p.Ball(12, 55, 6, 5, steel);
            p.Line(40, 58, 60, 56, 4, 0xFF3A3C42);
            return p;
        }
        if (frame == Falling)
        {
            p.Ball(32, 50, 20, 12, cloak);
            p.Ball(32, 46, 13, 11, steel);
            p.Ball(30, 32, 6, 6, Skin);
            Flash(p, 44, 44, 7);
            return p;
        }
        int la = frame == WalkA ? 2 : 0, lb = frame == WalkB ? 2 : 0;
        // The cloak behind him.
        p.Rect(10, 18, 54, 58, Mul(cloak, 0.8));
        for (int x = 10; x < 54; x += 6) p.Rect(x, 22, x + 1, 58, Mul(cloak, 0.6));
        p.Tube(21, 30, 44, 62 - la, Mul(steel, 0.8));
        p.Tube(34, 43, 44, 62 - lb, Mul(steel, 0.8));
        p.Rect(19, 59 - la, 31, 64 - la, 0xFF141414);
        p.Rect(33, 59 - lb, 45, 64 - lb, 0xFF141414);
        // The breastplate, trimmed in gold.
        for (int y = 18; y < 46; y++)
            for (int x = 16; x < 48; x++)
            {
                double u = (x - 32) / 16.0, v = (y - 32) / 14.0;
                if (u * u * 0.7 + v * v * 0.5 > 1) continue;
                p.Set(x, y, Mul(steel, 0.7 + 0.5 * Math.Cos(u * 1.4 + 0.3)));
            }
        p.Rect(16, 30, 48, 32, gold);
        p.Rect(31, 18, 33, 44, gold);
        p.Ball(17, 19, 7, 5, steel);
        p.Ball(47, 19, 7, 5, steel);
        // His head: a grey beard, the helmet with a red crest.
        p.Ball(32, 12, 6, 6.5, Skin);
        p.Ball(32, 16, 5, 3.5, 0xFFB8B8B8);
        p.Rect(29, 10, 31, 12, 0xFF101010);
        p.Rect(33, 10, 35, 12, 0xFF101010);
        p.Ball(32, 6, 7.5, 4.5, steel);
        p.Rect(31, 0, 33, 4, 0xFFC02020);
        // The rotary gun at his hip.
        p.Tube(22, 42, 36, 46, Mul(steel, 0.6));
        double cx = 32, cy = 40;
        if (frame is Aim or Shoot)
        {
            for (int i = 0; i < 6; i++)
            {
                double a = i * Math.Tau / 6 + (frame == Shoot ? 0.5 : 0);
                p.Disc(cx + Math.Cos(a) * 4.5, cy + Math.Sin(a) * 4.5, 1.8, 0xFF0A0A0A);
            }
            p.Disc(cx, cy, 2, 0xFF3A3C42);
            if (frame == Shoot) Flash(p, cx, cy, 13);
        }
        else
        {
            p.Line(20, 44, 48, 36, 6, 0xFF3A3C42);
            p.Line(20, 44, 48, 36, 2, 0xFF6A6C72);
        }
        p.Ball(24, 42, 3, 3, Skin);
        p.Ball(40, 41, 3, 3, Skin);
        return frame == Pain ? p.Tint(0xFFFFFFFF, 0.35) : p;
    }

    private static void Flash(Pix p, double x, double y, double r)
    {
        for (int i = 0; i < 8; i++)
        {
            double a = i * Math.PI / 4;
            p.Line(x, y, x + Math.Cos(a) * r * (i % 2 == 0 ? 1 : 0.6), y + Math.Sin(a) * r * (i % 2 == 0 ? 1 : 0.6), 2, 0xFFFFE060);
        }
        p.Disc(x, y, r * 0.45, 0xFFFFFFC0);
    }

    private static Pix EnemyArt(EnemyKind k, int frame)
    {
        if (k == EnemyKind.Baron) return BaronArt(frame);
        if (k == EnemyKind.Hound)
            return frame switch
            {
                Falling or Dead => HoundDown(frame == Falling),
                >= BackStand and <= BackB => HoundSide(frame, true),
                >= SideStand => HoundSide(frame, false),
                _ => HoundFront(frame),
            };
        var kit = KitOf(k);
        return frame switch
        {
            Falling or Dead => SoldierDown(kit, frame == Falling),
            >= BackStand and <= BackB => SoldierBack(kit, frame),
            >= SideStand => SoldierSide(kit, frame),
            _ => SoldierFront(kit, frame),
        };
    }

    // ───────────────────────────── the sets ─────────────────────────────

    private static readonly Dictionary<ThingKind, Pix> ThingCache = [];
    private static readonly Dictionary<(EnemyKind, int), Pix> EnemyCache = [];

    public static Pix Thing(ThingKind k)
    {
        lock (Gate)
        {
            if (ThingCache.TryGetValue(k, out var p)) return p;
            return ThingCache[k] = ThingArt(k);
        }
    }

    public static Pix Enemy(EnemyKind k, int frame)
    {
        lock (Gate)
        {
            if (EnemyCache.TryGetValue((k, frame), out var p)) return p;
            return EnemyCache[(k, frame)] = EnemyArt(k, frame);
        }
    }

    /// <summary>
    /// Which picture of a guard to show, from what he's doing and which way he faces as seen from (vx, vy), and
    /// whether to flip it. (rx, ry) is the viewer's right.
    /// </summary>
    public static (int Frame, bool Flip) FrameOf(Enemy e, double vx, double vy, double rx, double ry)
    {
        switch (e.State)
        {
            case EnemyState.Dead: return (e.Clock < 0.25 ? Falling : Dead, false);
            case EnemyState.Pain: return (Pain, false);
            case EnemyState.Aim: return (Aim, false);
            case EnemyState.Fire: return (e.Clock < 0.08 ? Shoot : Aim, false);
        }
        int step = e.Moving ? ((int)(e.Stride * 2.2) % 2 == 0 ? 1 : 2) : 0;
        if (e.Kind == EnemyKind.Baron) return (step, false);
        double rel = Math.Abs(Math.IEEERemainder(Math.Atan2(vy - e.Y, vx - e.X) - e.Facing, Math.Tau));
        if (rel < Math.PI / 4) return (Stand + step, false);
        if (rel > Math.PI * 3 / 4) return (BackStand + step, false);
        bool flip = Math.Cos(e.Facing) * rx + Math.Sin(e.Facing) * ry < 0;
        return (SideStand + step, flip);
    }
}
