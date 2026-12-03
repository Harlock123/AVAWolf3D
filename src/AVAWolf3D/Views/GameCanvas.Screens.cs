using Avalonia;
using Avalonia.Media;
using AVAWolf3D.Engine;

namespace AVAWolf3D.Views;

public sealed partial class GameCanvas
{
    private const double W = 1024, H = 768, ViewHeight = 640;
    private World? _backdrop;

    private void DrawScreen(DrawingContext dc)
    {
        var g = Engine;
        switch (g.State)
        {
            case GameState.Title: DrawBackdrop(dc); DrawTitle(dc); break;
            case GameState.ChooseSkill: DrawBackdrop(dc); DrawSkills(dc); break;
            case GameState.HighScores: DrawBackdrop(dc); DrawHighScores(dc); break;
            case GameState.EnterInitials: DrawBackdrop(dc); DrawInitials(dc); break;
            case GameState.GameOver: DrawPlay(dc); DrawGameOver(dc); break;
            default: DrawPlay(dc); break;
        }
        if (g.State == GameState.Paused)
        {
            dc.FillRectangle(Brush(0xD0000000), new Rect(0, 0, W, H));
            Text(dc, "PAUSED", new Point(512, 300), 80, Yellow, center: true);
            Text(dc, "ANY KEY TO CARRY ON - ESC TO QUIT", new Point(512, 360), 26, White, center: true);
        }
        if (g.State == GameState.Attract && (int)(_clock * 2) % 2 == 0)
            Text(dc, "DEMONSTRATION - PRESS ENTER TO PLAY", new Point(512, 40), 28, Yellow, center: true);
    }

    private static void Card(DrawingContext dc, Rect r)
    {
        dc.FillRectangle(Brush(0xE80C1020), r, 4);
        dc.DrawRectangle(null, Pen(0xFFD0A030, 3), r, 4, 4);
        dc.DrawRectangle(null, Pen(0xFF2A3A6A, 2), r.Deflate(6), 2, 2);
    }

    /// <summary>A slow turn round the Baron's great hall, behind the title and the tables.</summary>
    private void DrawBackdrop(DrawingContext dc)
    {
        _backdrop ??= new World(Castle.Floor(Castle.FloorCount - 1), new Random(1));
        _backdrop.Place(13.5, 13.5, -Math.PI / 2 + Math.Sin(_clock * 0.15) * 1.3);
        DrawView(dc, _backdrop);
        dc.FillRectangle(Brush(0xFF0C0E16), new Rect(0, ViewHeight, W, H - ViewHeight));
    }

    // ───────────────────────────── play ─────────────────────────────

    private void DrawPlay(DrawingContext dc)
    {
        var g = Engine;
        var w = g.World;
        var p = w.Player;
        DrawView(dc, w);
        if (p.Health > 0 && g.Phase != Phase.Tally) DrawWeapon(dc, p);
        if (p.Hurt > 0) dc.FillRectangle(Brush(Alpha(0xFFD01010, p.Hurt * 0.45)), new Rect(0, 0, W, ViewHeight));
        if (p.Glint > 0) dc.FillRectangle(Brush(Alpha(0xFFFFD060, p.Glint * 0.25)), new Rect(0, 0, W, ViewHeight));
        if (g.Phase == Phase.Dying)
        {
            dc.FillRectangle(Brush(Alpha(0xFF600000, Math.Min(0.85, g.PhaseTime / GameEngine.DyingSeconds))), new Rect(0, 0, W, ViewHeight));
            if (g.PhaseTime > 0.8) Text(dc, g.Lives > 1 ? "YOU ARE DOWN" : "YOU ARE DOWN FOR GOOD", new Point(512, 300), 64, White, center: true);
        }
        if (w.Message is { } msg) Text(dc, msg, new Point(512, 80), 34, Yellow, center: true);
        DrawHud(dc);
        if (g.Phase == Phase.Intro) DrawIntro(dc);
        if (g.Phase == Phase.Tally) DrawTally(dc);
    }

    private void DrawHud(DrawingContext dc)
    {
        var g = Engine;
        var p = g.World.Player;
        dc.FillRectangle(Brush(0xFF14203A), new Rect(0, ViewHeight, W, H - ViewHeight));
        for (int i = 0; i < 64; i++)
            dc.FillRectangle(Brush(Hash(i, 0, 3) % 2 == 0 ? 0xFF18264Au : 0xFF121C34u), new Rect(i * 16, ViewHeight, 16, H - ViewHeight));
        dc.DrawLine(Pen(0xFFD0A030, 3), new Point(0, ViewHeight + 1), new Point(W, ViewHeight + 1));

        Rect Box(double x, double w)
        {
            var r = new Rect(x, ViewHeight + 12, w, 104);
            dc.FillRectangle(Brush(0xFF080C18), r, 4);
            dc.DrawRectangle(null, Pen(0xFF3A4A7A, 2), r, 4, 4);
            return r;
        }

        void Value(double x, double w, string label, string value, uint colour)
        {
            Box(x, w);
            Text(dc, label, new Point(x + w / 2, ViewHeight + 30), 22, Dim, center: true);
            Text(dc, value, new Point(x + w / 2, ViewHeight + 76), 52, colour, center: true);
        }

        Value(10, 82, "FLOOR", $"{g.Floor + 1}", White);
        Value(100, 196, "SCORE", $"{g.Score:N0}", Yellow);
        Value(304, 82, "LIVES", $"{Math.Max(0, g.Lives)}", White);
        var face = Box(394, 104);
        using (dc.PushClip(face.Deflate(2))) DrawFace(dc, face.Deflate(2), p);
        Value(506, 140, "HEALTH", $"{Math.Max(0, p.Health)}%", p.Health > 50 ? 0xFF6AE86A : p.Health > 25 ? Orange : Red);
        Value(654, 100, "AMMO", $"{p.Ammo}", p.Ammo > 0 ? White : Red);
        var keys = Box(762, 62);
        Text(dc, "KEYS", new Point(keys.Center.X, ViewHeight + 30), 22, Dim, center: true);
        KeyIcon(dc, new Point(keys.Center.X, ViewHeight + 62), 0xFFE0B040, p.GoldKey);
        KeyIcon(dc, new Point(keys.Center.X, ViewHeight + 94), 0xFFD0D4DC, p.SilverKey);
        var gun = Box(832, 182);
        Text(dc, "WEAPON", new Point(gun.Center.X, ViewHeight + 30), 22, Dim, center: true);
        Text(dc, WeaponName(p.Weapon), new Point(gun.Center.X, ViewHeight + 66), 34, Cyan, center: true);
        string owned = string.Concat(Enumerable.Range(0, 4).Select(i => p.Has[i] ? $"{i + 1}" : "-"));
        Text(dc, owned, new Point(gun.Center.X, ViewHeight + 98), 22, Dim, center: true);
    }

    public static string WeaponName(Weapon w) => w switch
    {
        Weapon.Knife => "KNIFE", Weapon.Pistol => "PISTOL", Weapon.MachineGun => "MACHINE GUN", _ => "ROTARY GUN",
    };

    private static void KeyIcon(DrawingContext dc, Point at, uint colour, bool held)
    {
        uint c = held ? colour : 0xFF242A3A;
        dc.DrawEllipse(null, Pen(c, 4), new Point(at.X - 14, at.Y), 6, 6);
        dc.DrawLine(Pen(c, 4), new Point(at.X - 8, at.Y), new Point(at.X + 18, at.Y));
        dc.DrawLine(Pen(c, 3), new Point(at.X + 14, at.Y), new Point(at.X + 14, at.Y + 7));
        dc.DrawLine(Pen(c, 3), new Point(at.X + 8, at.Y), new Point(at.X + 8, at.Y + 6));
    }

    private void DrawIntro(DrawingContext dc)
    {
        var g = Engine;
        bool last = g.Floor == Castle.FloorCount - 1;
        dc.FillRectangle(Brush(Alpha(0xFF000000, Math.Max(0, 0.75 - g.PhaseTime * 0.2))), new Rect(0, 0, W, ViewHeight));
        Card(dc, new Rect(202, 200, 620, 190));
        Text(dc, $"FLOOR {g.Floor + 1} OF {Castle.FloorCount}", new Point(512, 246), 34, Dim, center: true);
        Text(dc, g.World.Plan.Name, new Point(512, 302), 60, Yellow, center: true);
        Text(dc, last ? "THE BARON IS WAITING" : "FIND THE LIFT UP", new Point(512, 356), 28, last ? Red : White, center: true);
    }

    private void DrawTally(DrawingContext dc)
    {
        var g = Engine;
        var w = g.World;
        dc.FillRectangle(Brush(0xC0000000), new Rect(0, 0, W, ViewHeight));
        Card(dc, new Rect(172, 60, 680, 520));
        Text(dc, $"FLOOR {g.Floor + 1} DONE", new Point(512, 110), 52, Yellow, center: true);
        Text(dc, w.Plan.Name, new Point(512, 154), 28, Dim, center: true);
        int secs = (int)w.Time;
        var rows = new (string Label, string Value, int Bonus)[]
        {
            ("GUARDS DOWN", $"{GameEngine.Percent(w.Kills, w.EnemyTotal)}%", g.Bonus.Kills),
            ("SECRETS FOUND", $"{GameEngine.Percent(w.SecretsFound, w.SecretTotal)}%", g.Bonus.Secrets),
            ("TREASURE TAKEN", $"{GameEngine.Percent(w.TreasureFound, w.TreasureTotal)}%", g.Bonus.Treasure),
            ("TIME", $"{secs / 60}:{secs % 60:00}  PAR {w.Plan.Par / 60}:{w.Plan.Par % 60:00}", g.Bonus.Time),
        };
        for (int i = 0; i < rows.Length; i++)
        {
            if (g.PhaseTime < 0.5 + i * 0.6) break;
            double y = 214 + i * 76;
            Text(dc, rows[i].Label, new Point(222, y), 34, White);
            Text(dc, rows[i].Value, new Point(802, y), 34, Cyan, right: true);
            Text(dc, rows[i].Bonus > 0 ? $"BONUS {rows[i].Bonus:N0}" : "NO BONUS", new Point(802, y + 30), 24, rows[i].Bonus > 0 ? Yellow : Dim, right: true);
        }
        if (g.PhaseTime > 3) Text(dc, $"SCORE {g.Score:N0}", new Point(512, 534), 46, Yellow, center: true);
    }

    private void DrawGameOver(DrawingContext dc)
    {
        var g = Engine;
        dc.FillRectangle(Brush(0x90000000), new Rect(0, 0, W, H));
        Card(dc, new Rect(172, 170, 680, 360));
        Text(dc, g.Won ? "THE CASTLE IS YOURS" : "GAME OVER", new Point(512, 240), g.Won ? 64 : 84, g.Won && (int)(_clock * 4) % 2 == 0 ? White : Yellow, center: true);
        Text(dc, g.Won ? "THE BARON IS DOWN, AND YOU ARE OUT OVER THE ROOF" : $"LOST ON FLOOR {g.Floor + 1}: {g.World.Plan.Name}", new Point(512, 310), 30, White, center: true);
        Text(dc, $"SCORE {g.Score:N0}", new Point(512, 390), 56, Cyan, center: true);
        if (g.StateTime > 1.5) Text(dc, "PRESS ENTER", new Point(512, 480), 28, White, center: true);
    }

    // ───────────────────────────── the title, the difficulty and the scores ─────────────────────────────

    private void DrawTitle(DrawingContext dc)
    {
        dc.FillRectangle(Brush(0x78000000), new Rect(0, 0, W, ViewHeight));
        Text(dc, "A V A", new Point(512, 70), 40, Dim, center: true);
        Text(dc, "WOLF 3D", new Point(512, 156), 150, Yellow, center: true);
        Text(dc, "BREAK OUT OF THE CELLS, FIGHT UP THROUGH WOLF CASTLE, AND SETTLE WITH THE BARON", new Point(512, 250), 26, White, center: true);
        Text(dc, "NINE FLOORS OF SENTRIES, HOUNDS, IRON GUARDS AND OFFICERS. FIND THE KEYS, PUSH THE WALLS", new Point(512, 300), 22, White, center: true);
        Text(dc, "THAT GIVE, TAKE THE TREASURE, AND REACH EACH LIFT UP. THE BARON WAITS AT THE TOP.", new Point(512, 326), 22, White, center: true);
        if ((int)(_clock * 2) % 2 == 0) Text(dc, "PRESS ENTER TO START", new Point(512, 420), 46, Yellow, center: true);
        Text(dc, "UP/DOWN OR W/S: WALK   LEFT/RIGHT: TURN   A/D: STEP ASIDE   SHIFT: RUN", new Point(512, 680), 22, 0xFFE0D0B0, center: true);
        Text(dc, "CTRL OR F: FIRE   SPACE OR E: OPEN, PUSH, PULL THE LEVER   1-4, Q, TAB: WEAPON", new Point(512, 710), 22, 0xFFE0D0B0, center: true);
        Text(dc, "P: PAUSE   M: SOUND", new Point(512, 740), 20, Dim, center: true);
    }

    private void DrawSkills(DrawingContext dc)
    {
        var g = Engine;
        dc.FillRectangle(Brush(0x90000000), new Rect(0, 0, W, H));
        Card(dc, new Rect(192, 110, 640, 520));
        Text(dc, "HOW TOUGH ARE YOU?", new Point(512, 170), 56, Yellow, center: true);
        for (int i = 0; i < GameEngine.SkillNames.Length; i++)
        {
            double y = 260 + i * 84;
            bool sel = i == g.Skill;
            if (sel)
            {
                dc.FillRectangle(Brush(0xFF2A3A6A), new Rect(232, y - 30, 560, 72), 4);
                Text(dc, ">", new Point(256, y), 44, Red, center: true);
            }
            Text(dc, GameEngine.SkillNames[i], new Point(290, y - 4), 44, sel ? White : Dim);
            Text(dc, GameEngine.SkillNotes[i], new Point(290, y + 26), 22, sel ? Cyan : 0xFF5A6A90);
        }
        Text(dc, "UP/DOWN TO CHOOSE, ENTER TO GO IN", new Point(512, 600), 26, White, center: true);
    }

    private void DrawHighScores(DrawingContext dc)
    {
        var g = Engine;
        dc.FillRectangle(Brush(0x90000000), new Rect(0, 0, W, H));
        Card(dc, new Rect(182, 70, 660, 640));
        Text(dc, "HIGH SCORES", new Point(512, 124), 64, Yellow, center: true);
        Text(dc, "RANK NAME     SCORE  FLOOR", new Point(512, 196), 30, Dim, center: true);
        var entries = g.HighScores.Entries;
        for (int i = 0; i < entries.Count; i++)
        {
            var e = entries[i];
            bool mine = i == g.NewEntryIndex && (int)(_clock * 4) % 2 == 0;
            Text(dc, $"{i + 1,2}.  {e.Initials}  {e.Score,9:N0}   {e.Stage,4}", new Point(512, 240 + i * 42), 34, mine ? Red : i == 0 ? Yellow : White, center: true);
        }
        Text(dc, "PRESS ENTER TO PLAY", new Point(512, 680), 30, White, center: true);
    }

    private void DrawInitials(DrawingContext dc)
    {
        var g = Engine;
        dc.FillRectangle(Brush(0x90000000), new Rect(0, 0, W, H));
        Card(dc, new Rect(182, 140, 660, 460));
        Text(dc, "A NEW HIGH SCORE!", new Point(512, 200), 64, Yellow, center: true);
        Text(dc, $"{g.Score:N0}", new Point(512, 270), 52, Cyan, center: true);
        Text(dc, "ENTER YOUR INITIALS", new Point(512, 350), 34, Dim, center: true);
        if (g.Initials is { } entry)
        {
            string s = entry.Initials;
            for (int i = 0; i < s.Length; i++)
            {
                bool cur = i == entry.Cursor && (int)(_clock * 3) % 2 == 0;
                Text(dc, s[i].ToString(), new Point(452 + i * 60, 440), 80, cur ? Red : Yellow, center: true);
                dc.FillRectangle(Brush(i == entry.Cursor ? Red : Dim), new Rect(430 + i * 60, 480, 44, 4));
            }
        }
        Text(dc, "TYPE, OR UP/DOWN AND SPACE; ENTER WHEN DONE", new Point(512, 560), 26, White, center: true);
    }
}
