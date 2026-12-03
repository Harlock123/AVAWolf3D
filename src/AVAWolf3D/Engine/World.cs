namespace AVAWolf3D.Engine;

/// <summary>
/// One frame of the player's controls. Move +1 is forward, Turn +1 turns right, Strafe +1 steps right. Weapon steps
/// to the next (+1) or last (−1) weapon held; Select picks one outright (1 to 4), 0 being none.
/// </summary>
public readonly record struct Controls(int Move = 0, int Turn = 0, int Strafe = 0, bool Fire = false, bool Use = false,
    int Weapon = 0, bool Run = false, int Select = 0);

/// <summary>Sounds the game asks for; the host decides how they sound.</summary>
public enum Sfx
{
    Knife, Pistol, MachineGun, RotaryGun, Empty, DoorOpen, DoorClose, Locked, PushWall, Pickup, Treasure, Health, Key,
    WeaponGet, ExtraLife, SentryAlert, HoundAlert, IronAlert, OfficerAlert, BaronAlert, EnemyShot, Bite, EnemyHurt,
    EnemyDie, HoundDie, BaronDie, PlayerHurt, PlayerDie, Lift, Tally, Select,
    TitleTune, LevelTune, BossTune, GameOverTune, VictoryTune, MusicStop,
}

public enum Weapon { Knife, Pistol, MachineGun, RotaryGun }

public sealed class Door
{
    public required int X, Y;
    public required Cell Kind;
    /// <summary>The panel runs along x (walls left and right of it), so you walk through it up or down the map.</summary>
    public required bool AcrossX;
    /// <summary>0 shut to 1 open.</summary>
    public double Open;
    public int Moving;
    public double Held;
}

/// <summary>
/// A secret wall. Pushed, it slides away from you a square at a time, two squares at most, and stops there as an
/// ordinary wall. While it moves, both the square it's leaving and the one it's entering are marked
/// <see cref="Cell.Push"/>, and <see cref="Offset"/> says how far it has gone.
/// </summary>
public sealed class PushWall
{
    public int X, Y, Dx, Dy;
    public double Offset;
    public int Travelled;
    public bool Moving;
    /// <summary>The wall it's drawn as: the same as the walls beside it, so it gives nothing away.</summary>
    public Cell Looks = Cell.Wall;
}

public sealed class Thing
{
    public required ThingKind Kind;
    public required double X, Y;
    public bool Taken;
    /// <summary>Dropped by a fallen guard: a clip from a guard holds half as many rounds.</summary>
    public bool Dropped;
    public bool Blocks => Kind is ThingKind.Pillar or ThingKind.Table or ThingKind.Armour or ThingKind.Barrel or ThingKind.Plant;
    public bool Decor => Blocks || Kind is ThingKind.Lamp or ThingKind.Bones or ThingKind.Puddle;
    public bool Treasure => Kind is ThingKind.Candlestick or ThingKind.Goblet or ThingKind.Casket or ThingKind.Crown;
}

public enum EnemyState { Idle, Chase, Aim, Fire, Pain, Dead }

public sealed class Enemy
{
    public required EnemyKind Kind;
    public double X, Y;
    /// <summary>The way he faces, in radians (0 east, growing clockwise on the map).</summary>
    public double Facing;
    /// <summary>Walking a beat back and forth (until roused).</summary>
    public bool Patrol;
    public EnemyState State;
    public double Health;
    public double Timer, Cooldown, Wake = -1;
    /// <summary>Time spent in the current state, for the drawing.</summary>
    public double Clock;
    /// <summary>Distance walked, for the walking frames.</summary>
    public double Stride;
    public int Shots;
    public bool Alive => State != EnemyState.Dead;
    public bool Moving;
    public double Radius => Kind switch { EnemyKind.Baron => 0.42, EnemyKind.Hound => 0.3, _ => 0.32 };
    public double Speed => Kind switch { EnemyKind.Hound => 3.2, EnemyKind.Officer => 2.3, EnemyKind.IronGuard => 1.7, EnemyKind.Baron => 1.15, _ => 1.5 };
    public double BeatSpeed => Kind == EnemyKind.Hound ? 1.5 : 0.9;
    public int Points => Kind switch { EnemyKind.Hound => 200, EnemyKind.IronGuard => 500, EnemyKind.Officer => 400, EnemyKind.Baron => 5000, _ => 100 };
    public static double MaxHealth(EnemyKind k) => k switch
    {
        EnemyKind.Hound => 15, EnemyKind.IronGuard => 50, EnemyKind.Officer => 50, EnemyKind.Baron => 850, _ => 25,
    };
}

public sealed class Player
{
    public const int MaxHealth = 100, MaxAmmo = 99, StartAmmo = 8;
    public double X, Y, Angle;
    public int Health = MaxHealth, Ammo = StartAmmo;
    public Weapon Weapon = Weapon.Pistol;
    public readonly bool[] Has = [true, true, false, false];
    public bool GoldKey, SilverKey;
    public double Cooldown;
    /// <summary>Seconds since the last shot, for the gun's kick and flash.</summary>
    public double SinceShot = 9;
    public double Hurt, Glint, Bob;
    /// <summary>Seconds of the grin on the face in the status bar, after a new gun or a medal.</summary>
    public double Grin;
    /// <summary>Which way the last hit came from, for the face to look (−1 left, 0 ahead, +1 right).</summary>
    public int HitFrom;
    public bool Running;
    public double DirX => Math.Cos(Angle);
    public double DirY => Math.Sin(Angle);
}

/// <summary>The grid of squares, its doors and its push walls.</summary>
public sealed class Map
{
    private readonly Cell[,] _cells;
    private readonly Dictionary<(int, int), Door> _doors = [];
    private readonly Dictionary<(int, int), PushWall> _pushes = [];

    public Map(int w, int h)
    {
        Width = w;
        Height = h;
        _cells = new Cell[w, h];
    }

    public int Width { get; }
    public int Height { get; }
    public IEnumerable<Door> Doors => _doors.Values;
    public IEnumerable<PushWall> Pushes => _pushes.Values.Distinct();

    public Cell this[int x, int y]
    {
        get => Inside(x, y) ? _cells[x, y] : Cell.Wall;
        set => _cells[x, y] = value;
    }

    public bool Inside(int x, int y) => x >= 0 && y >= 0 && x < Width && y < Height;
    public static bool IsDoor(Cell c) => c is Cell.Door or Cell.GoldDoor or Cell.SilverDoor;
    public static bool IsWall(Cell c) => c is Cell.Wall or Cell.Feature or Cell.Alt or Cell.Push or Cell.Lift;
    public Door? DoorAt(int x, int y) => _doors.GetValueOrDefault((x, y));
    public void AddDoor(Door d) => _doors[(d.X, d.Y)] = d;
    public PushWall? PushAt(int x, int y) => _pushes.GetValueOrDefault((x, y));
    public void SetPush(int x, int y, PushWall? p)
    {
        if (p == null) _pushes.Remove((x, y));
        else _pushes[(x, y)] = p;
    }

    /// <summary>Whether a body can't stand in this square: a wall, or a door that isn't nearly open.</summary>
    public bool Solid(int x, int y)
    {
        var c = this[x, y];
        if (c == Cell.Floor) return false;
        if (IsDoor(c)) return DoorAt(x, y)!.Open < 0.85;
        return true;
    }
}

/// <summary>
/// A floor in play: the map, its doors and secrets, the things lying about, the guards and the player. <see cref="Tick"/>
/// advances it by one fixed step. Everything random comes from the seeded <see cref="Random"/> it's given.
/// </summary>
public sealed class World
{
    public const double Step = 1.0 / 60;
    public const double PlayerRadius = 0.22, WalkSpeed = 3.4, RunSpeed = 5.6, TurnSpeed = 2.7, PushSpeed = 1.1;

    /// <summary>How hard each difficulty hits you, and how quickly the guards react.</summary>
    public static readonly double[] HitScale = [0.5, 0.75, 1.0, 1.25];
    public static readonly double[] ReactScale = [1.6, 1.0, 0.8, 0.6];

    public Map Map { get; }
    public LevelPlan Plan { get; }
    public int Skill { get; }
    public Player Player { get; } = new();
    public List<Thing> Things { get; } = [];
    public List<Enemy> Enemies { get; } = [];
    public List<Sfx> Heard { get; } = [];
    public string? Message { get; private set; }
    public double MessageTime { get; private set; }
    public double Time { get; private set; }
    public bool Finished { get; private set; }
    /// <summary>The demonstration and some tests play without being hurt.</summary>
    public bool Invulnerable { get; set; }
    public int Score { get; set; }
    public int Kills { get; private set; }
    public int TreasureFound { get; private set; }
    public int SecretsFound { get; private set; }
    public int EnemyTotal { get; }
    public int TreasureTotal { get; }
    public int SecretTotal { get; }
    /// <summary>Medals picked up on this floor: an extra life each, which the game counts in.</summary>
    public int LivesWon { get; set; }

    private readonly Random _random;
    private readonly int[,] _flow, _sound;
    private double _flowTimer;
    private bool _firePrev, _usePrev;
    private int _weaponPrev;

    public World(LevelPlan plan, Random random, int skill = 1)
    {
        Plan = plan;
        Skill = Math.Clamp(skill, 0, 3);
        _random = random;
        Map = new Map(plan.Width, plan.Height);
        _flow = new int[plan.Width, plan.Height];
        _sound = new int[plan.Width, plan.Height];
        for (int y = 0; y < plan.Height; y++)
            for (int x = 0; x < plan.Width; x++)
            {
                char ch = plan.Rows[y][x];
                Map[x, y] = ch switch
                {
                    '#' => Cell.Wall, 'B' => Cell.Feature, 'X' => Cell.Alt, 'P' => Cell.Push, 'L' => Cell.Lift,
                    'D' => Cell.Door, 'G' => Cell.GoldDoor, 'S' => Cell.SilverDoor,
                    _ => Cell.Floor,
                };
                if (ch == '@')
                {
                    Player.X = x + 0.5;
                    Player.Y = y + 0.5;
                    Player.Angle = plan.StartAngle;
                }
            }

        for (int y = 0; y < plan.Height; y++)
            for (int x = 0; x < plan.Width; x++)
            {
                if (Map.IsDoor(Map[x, y]))
                    Map.AddDoor(new Door { X = x, Y = y, Kind = Map[x, y], AcrossX = Map.IsWall(Map[x - 1, y]) && Map.IsWall(Map[x + 1, y]) });
                if (Map[x, y] == Cell.Push)
                {
                    // It wears the walls beside it, so it doesn't stand out.
                    var beside = new[] { Map[x - 1, y], Map[x + 1, y], Map[x, y - 1], Map[x, y + 1] }
                        .Where(c => c is Cell.Wall or Cell.Alt or Cell.Feature).DefaultIfEmpty(Cell.Wall);
                    var looks = beside.GroupBy(c => c == Cell.Feature ? Cell.Wall : c).OrderByDescending(g => g.Count()).First().Key;
                    Map.SetPush(x, y, new PushWall { X = x, Y = y, Looks = looks });
                }
            }

        foreach (var i in plan.Items) Things.Add(new Thing { Kind = i.Kind, X = i.X + 0.5, Y = i.Y + 0.5 });
        foreach (var p in plan.Posts.Where(p => p.Skill <= Skill))
            Enemies.Add(new Enemy
            {
                Kind = p.Kind, X = p.X + 0.5, Y = p.Y + 0.5, Facing = p.Facing, Patrol = p.Patrol,
                Health = Enemy.MaxHealth(p.Kind) * (p.Kind == EnemyKind.Baron ? 0.6 + Skill * 0.15 : 1),
            });

        EnemyTotal = Enemies.Count;
        TreasureTotal = Things.Count(t => t.Treasure);
        SecretTotal = Map.Pushes.Count();
        BuildFlow();
    }

    public void Say(string text, double seconds = 2)
    {
        Message = text;
        MessageTime = seconds;
    }

    /// <summary>Whether a body of this radius can't be at (x, y): walls, shut doors and furniture.</summary>
    public bool Blocked(double x, double y, double r)
    {
        int x0 = (int)Math.Floor(x - r), x1 = (int)Math.Floor(x + r), y0 = (int)Math.Floor(y - r), y1 = (int)Math.Floor(y + r);
        for (int cy = y0; cy <= y1; cy++)
            for (int cx = x0; cx <= x1; cx++)
                if (Map.Solid(cx, cy)) return true;
        foreach (var t in Things)
            if (t.Blocks && Math.Abs(t.X - x) < 0.3 + r && Math.Abs(t.Y - y) < 0.3 + r) return true;
        return false;
    }

    /// <summary>Slides a body by (dx, dy), one axis at a time, so it glides along walls instead of sticking.</summary>
    public void Slide(ref double x, ref double y, double dx, double dy, double r)
    {
        if (!Blocked(x + dx, y, r)) x += dx;
        if (!Blocked(x, y + dy, r)) y += dy;
    }

    // ───────────────────────────── one step ─────────────────────────────

    public void Tick(Controls c)
    {
        double dt = Step;
        Time += dt;
        if (MessageTime > 0 && (MessageTime -= dt) <= 0) Message = null;
        var p = Player;
        p.Hurt = Math.Max(0, p.Hurt - dt * 1.5);
        p.Glint = Math.Max(0, p.Glint - dt * 2);
        p.Grin = Math.Max(0, p.Grin - dt);
        p.SinceShot += dt;
        p.Cooldown = Math.Max(0, p.Cooldown - dt);

        if (p.Health > 0 && !Finished)
        {
            Move(c, dt);
            ChooseWeapon(c);
            bool hold = p.Weapon is Weapon.MachineGun or Weapon.RotaryGun;
            bool fire = c.Fire && (!_firePrev || hold);
            if (fire && p.Cooldown <= 0) Shoot();
            if (c.Use && !_usePrev) Use();
            PickUp();
        }
        _firePrev = c.Fire;
        _usePrev = c.Use;

        foreach (var d in Map.Doors) DoorStep(d, dt);
        foreach (var w in Map.Pushes.Where(w => w.Moving).ToList()) PushStep(w, dt);
        if ((_flowTimer -= dt) <= 0) { BuildFlow(); _flowTimer = 0.25; }
        foreach (var e in Enemies) Think(e, dt);
    }

    private void Move(Controls c, double dt)
    {
        var p = Player;
        double speed = c.Run ? RunSpeed : WalkSpeed;
        p.Angle += c.Turn * TurnSpeed * (c.Run ? 1.25 : 1) * dt;
        p.Angle = Math.IEEERemainder(p.Angle, Math.Tau);
        double fx = p.DirX, fy = p.DirY, rx = -fy, ry = fx;
        double mx = fx * c.Move + rx * c.Strafe, my = fy * c.Move + ry * c.Strafe;
        double len = Math.Sqrt(mx * mx + my * my);
        p.Running = len > 0 && c.Run;
        if (len > 0)
        {
            mx = mx / len * speed * dt;
            my = my / len * speed * dt;
            double x = p.X, y = p.Y;
            Slide(ref x, ref y, mx, my, PlayerRadius);
            p.X = x;
            p.Y = y;
            p.Bob += dt * speed * 2.2;
        }
    }

    private void ChooseWeapon(Controls c)
    {
        var p = Player;
        if (c.Select is >= 1 and <= 4 && p.Has[c.Select - 1] && (Weapon)(c.Select - 1) != p.Weapon) { p.Weapon = (Weapon)(c.Select - 1); p.Cooldown = 0.2; }
        if (c.Weapon != 0 && c.Weapon != _weaponPrev)
        {
            for (int k = 1; k <= 4; k++)
            {
                int n = (((int)p.Weapon + c.Weapon * k) % 4 + 4) % 4;
                if (p.Has[n]) { p.Weapon = (Weapon)n; p.Cooldown = 0.2; break; }
            }
        }
        _weaponPrev = c.Weapon;
    }

    public static (double Cooldown, int Ammo, double Spread, int Low, int High, double Range) Stats(Weapon w) => w switch
    {
        Weapon.Knife => (0.4, 0, 0, 15, 30, 1.3),
        Weapon.Pistol => (0.36, 1, 0.012, 12, 26, 40),
        Weapon.MachineGun => (0.12, 1, 0.025, 10, 22, 40),
        _ => (0.075, 1, 0.035, 10, 22, 40),
    };

    private void Shoot()
    {
        var p = Player;
        var s = Stats(p.Weapon);
        if (s.Ammo > 0 && p.Ammo < s.Ammo)
        {
            Heard.Add(Sfx.Empty);
            p.Cooldown = 0.35;
            p.Weapon = Weapon.Knife;
            Say("OUT OF AMMUNITION", 1.5);
            return;
        }
        p.Ammo -= s.Ammo;
        p.Cooldown = s.Cooldown;
        p.SinceShot = 0;
        Heard.Add(p.Weapon switch { Weapon.Knife => Sfx.Knife, Weapon.Pistol => Sfx.Pistol, Weapon.MachineGun => Sfx.MachineGun, _ => Sfx.RotaryGun });
        if (p.Weapon != Weapon.Knife) Noise();
        double a = p.Angle + (_random.NextDouble() - 0.5) * 2 * s.Spread;
        var (target, dist) = Aimed(p.X, p.Y, a, s.Range);
        if (target != null)
        {
            double falloff = p.Weapon == Weapon.Knife ? 1 : Math.Max(0.45, 1 - dist / 18);
            // A guard who hasn't seen you coming takes it worse.
            if (target.State == EnemyState.Idle) falloff *= 1.6;
            Damage(target, _random.Next(s.Low, s.High + 1) * falloff);
        }
        if (p.Weapon != Weapon.Knife && p.Ammo < s.Ammo) BestWeapon();
    }

    private void BestWeapon()
    {
        var p = Player;
        for (int w = 3; w >= 0; w--)
            if (p.Has[w] && (w == 0 || p.Ammo >= Stats((Weapon)w).Ammo)) { p.Weapon = (Weapon)w; return; }
    }

    /// <summary>The nearest living enemy on a line from (x, y) at angle <paramref name="a"/>, in front of any wall.</summary>
    public (Enemy? Target, double Distance) Aimed(double x, double y, double a, double range)
    {
        double dx = Math.Cos(a), dy = Math.Sin(a);
        double wall = Raycaster.Cast(Map, x, y, dx, dy).Distance;
        Enemy? best = null;
        double bestD = Math.Min(range, wall);
        foreach (var e in Enemies)
        {
            if (!e.Alive) continue;
            double ex = e.X - x, ey = e.Y - y;
            double along = ex * dx + ey * dy;
            if (along <= 0 || along >= bestD) continue;
            double off = Math.Abs(ex * dy - ey * dx);
            if (off < e.Radius) { best = e; bestD = along; }
        }
        return (best, bestD);
    }

    private void Damage(Enemy e, double amount)
    {
        e.Health -= amount;
        Wake(e, 0);
        if (e.Health <= 0)
        {
            e.State = EnemyState.Dead;
            e.Clock = 0;
            Kills++;
            Score += e.Points;
            Heard.Add(e.Kind switch { EnemyKind.Baron => Sfx.BaronDie, EnemyKind.Hound => Sfx.HoundDie, _ => Sfx.EnemyDie });
            var drop = e.Kind switch
            {
                EnemyKind.Baron => ThingKind.GoldKey,
                EnemyKind.Hound => (ThingKind?)null,
                EnemyKind.IronGuard when !Player.Has[(int)Weapon.MachineGun] => ThingKind.MachineGun,
                _ => ThingKind.Clip,
            };
            if (drop is { } k) Things.Add(new Thing { Kind = k, X = e.X, Y = e.Y, Dropped = true });
            if (e.Kind == EnemyKind.Baron) Say("THE BARON IS DOWN! HE HAD THE GOLD KEY", 4);
            return;
        }
        Heard.Add(Sfx.EnemyHurt);
        if (e.Kind != EnemyKind.Baron && _random.NextDouble() < 0.7)
        {
            e.State = EnemyState.Pain;
            e.Timer = 0.25;
            e.Clock = 0;
        }
    }

    /// <summary>
    /// A gunshot: every guard within earshot comes to look. Sound carries through open floor and open doors, and
    /// a shut door stops it.
    /// </summary>
    private void Noise()
    {
        for (int y = 0; y < Map.Height; y++)
            for (int x = 0; x < Map.Width; x++) _sound[x, y] = -1;
        int px = (int)Player.X, py = (int)Player.Y;
        var q = new Queue<(int X, int Y)>();
        _sound[px, py] = 0;
        q.Enqueue((px, py));
        while (q.Count > 0)
        {
            var (x, y) = q.Dequeue();
            if (_sound[x, y] >= 22) continue;
            foreach (var (nx, ny) in new[] { (x + 1, y), (x - 1, y), (x, y + 1), (x, y - 1) })
            {
                if (!Map.Inside(nx, ny) || _sound[nx, ny] >= 0) continue;
                var c = Map[nx, ny];
                if (c != Cell.Floor && !(Map.IsDoor(c) && Map.DoorAt(nx, ny)!.Open > 0.2)) continue;
                _sound[nx, ny] = _sound[x, y] + 1;
                q.Enqueue((nx, ny));
            }
        }
        foreach (var e in Enemies)
        {
            if (!e.Alive || e.State != EnemyState.Idle) continue;
            int cx = (int)e.X, cy = (int)e.Y;
            if (Map.Inside(cx, cy) && _sound[cx, cy] >= 0) Wake(e, (0.2 + _random.NextDouble() * 0.4) * ReactScale[Skill]);
        }
    }

    private void Wake(Enemy e, double delay)
    {
        if (e.State != EnemyState.Idle || e.Wake >= 0) return;
        e.Wake = delay;
    }

    private void Use()
    {
        var p = Player;
        // Look at the square just in front.
        for (double reach = 0.5; reach <= 1.3; reach += 0.4)
        {
            int cx = (int)Math.Floor(p.X + p.DirX * reach), cy = (int)Math.Floor(p.Y + p.DirY * reach);
            var cell = Map[cx, cy];
            if (cell == Cell.Lift)
            {
                Finished = true;
                Heard.Add(Sfx.Lift);
                return;
            }
            if (Map.DoorAt(cx, cy) is { } d)
            {
                if (d.Kind == Cell.GoldDoor && !p.GoldKey) { Say("THIS DOOR NEEDS THE GOLD KEY"); Heard.Add(Sfx.Locked); return; }
                if (d.Kind == Cell.SilverDoor && !p.SilverKey) { Say("THIS DOOR NEEDS THE SILVER KEY"); Heard.Add(Sfx.Locked); return; }
                OpenDoor(d);
                return;
            }
            if (cell == Cell.Push && Map.PushAt(cx, cy) is { Moving: false, Travelled: 0 } w)
            {
                Push(w);
                return;
            }
            if (cell != Cell.Floor) return;
        }
    }

    public void OpenDoor(Door d)
    {
        if (d.Moving == 1 || d.Open >= 1) { d.Held = 0; return; }
        d.Moving = 1;
        Heard.Add(Sfx.DoorOpen);
    }

    /// <summary>Pushes a secret wall away from the player, if the square behind it is clear.</summary>
    public bool Push(PushWall w)
    {
        var p = Player;
        double ox = w.X + 0.5 - p.X, oy = w.Y + 0.5 - p.Y;
        (w.Dx, w.Dy) = Math.Abs(ox) > Math.Abs(oy) ? (Math.Sign(ox), 0) : (0, Math.Sign(oy));
        if (!ClearFor(w)) return false;
        w.Moving = true;
        Map[w.X + w.Dx, w.Y + w.Dy] = Cell.Push;
        Map.SetPush(w.X + w.Dx, w.Y + w.Dy, w);
        SecretsFound++;
        Heard.Add(Sfx.PushWall);
        Say("A SECRET!", 1.5);
        return true;
    }

    private bool ClearFor(PushWall w)
    {
        int nx = w.X + w.Dx, ny = w.Y + w.Dy;
        if (Map[nx, ny] != Cell.Floor) return false;
        bool In(double x, double y, double r) => x + r > nx && x - r < nx + 1 && y + r > ny && y - r < ny + 1;
        if (In(Player.X, Player.Y, PlayerRadius)) return false;
        return !Enemies.Any(e => e.Alive && In(e.X, e.Y, e.Radius)) && !Things.Any(t => t.Blocks && In(t.X, t.Y, 0.3));
    }

    private void PushStep(PushWall w, double dt)
    {
        w.Offset += dt * PushSpeed;
        if (w.Offset < 1) return;
        // Into the next square: the one it left is open floor now.
        Map[w.X, w.Y] = Cell.Floor;
        Map.SetPush(w.X, w.Y, null);
        w.X += w.Dx;
        w.Y += w.Dy;
        w.Offset = 0;
        w.Travelled++;
        if (w.Travelled < 2 && ClearFor(w))
        {
            Map[w.X + w.Dx, w.Y + w.Dy] = Cell.Push;
            Map.SetPush(w.X + w.Dx, w.Y + w.Dy, w);
            return;
        }
        // There it stays: an ordinary wall.
        w.Moving = false;
        Map[w.X, w.Y] = w.Looks;
        Map.SetPush(w.X, w.Y, null);
        BuildFlow();
    }

    private bool Occupied(Door d)
    {
        bool In(double x, double y, double r) => x + r > d.X && x - r < d.X + 1 && y + r > d.Y && y - r < d.Y + 1;
        if (In(Player.X, Player.Y, PlayerRadius)) return true;
        return Enemies.Any(e => In(e.X, e.Y, e.Radius)) || Things.Any(t => !t.Taken && !t.Decor && In(t.X, t.Y, 0.1));
    }

    private void DoorStep(Door d, double dt)
    {
        if (d.Moving == 1)
        {
            d.Open = Math.Min(1, d.Open + dt * 1.6);
            if (d.Open >= 1) { d.Moving = 0; d.Held = 0; }
        }
        else if (d.Moving == -1)
        {
            // Something in the way: it opens again.
            if (Occupied(d)) { d.Moving = 1; return; }
            d.Open = Math.Max(0, d.Open - dt * 1.6);
            if (d.Open <= 0) d.Moving = 0;
        }
        else if (d.Open >= 1 && (d.Held += dt) > 5 && !Occupied(d))
        {
            d.Moving = -1;
            Heard.Add(Sfx.DoorClose);
        }
    }

    private void PickUp()
    {
        var p = Player;
        foreach (var t in Things)
        {
            if (t.Taken || t.Decor) continue;
            if (Math.Abs(t.X - p.X) > 0.55 || Math.Abs(t.Y - p.Y) > 0.55) continue;
            if (!Take(t)) continue;
            t.Taken = true;
            p.Glint = 0.6;
        }
    }

    private bool Take(Thing t)
    {
        var p = Player;
        switch (t.Kind)
        {
            case ThingKind.Food or ThingKind.FirstAid:
                if (p.Health >= Player.MaxHealth) return false;
                p.Health = Math.Min(Player.MaxHealth, p.Health + (t.Kind == ThingKind.FirstAid ? 25 : 10));
                Heard.Add(Sfx.Health);
                Say(t.Kind == ThingKind.FirstAid ? "A FIRST-AID KIT" : "A HOT MEAL", 1.2);
                return true;
            case ThingKind.Clip:
                if (p.Ammo >= Player.MaxAmmo) return false;
                p.Ammo = Math.Min(Player.MaxAmmo, p.Ammo + (t.Dropped ? 4 : 8));
                Heard.Add(Sfx.Pickup);
                if (p.Weapon == Weapon.Knife) BestWeapon();
                Say(t.Dropped ? "A GUARD'S CLIP" : "A CLIP OF ROUNDS", 1.2);
                return true;
            case ThingKind.Candlestick or ThingKind.Goblet or ThingKind.Casket or ThingKind.Crown:
                int worth = TreasureValue(t.Kind);
                Score += worth;
                TreasureFound++;
                Heard.Add(Sfx.Treasure);
                Say($"{TreasureName(t.Kind)} +{worth}", 1.2);
                return true;
            case ThingKind.GoldKey:
                p.GoldKey = true;
                Heard.Add(Sfx.Key);
                Say("THE GOLD KEY");
                return true;
            case ThingKind.SilverKey:
                p.SilverKey = true;
                Heard.Add(Sfx.Key);
                Say("THE SILVER KEY");
                return true;
            case ThingKind.MachineGun or ThingKind.RotaryGun:
            {
                int w = t.Kind == ThingKind.MachineGun ? 2 : 3;
                bool had = p.Has[w];
                p.Has[w] = true;
                if ((int)p.Weapon < w) p.Weapon = (Weapon)w;
                p.Ammo = Math.Min(Player.MaxAmmo, p.Ammo + 6);
                Heard.Add(had ? Sfx.Pickup : Sfx.WeaponGet);
                if (!had) p.Grin = 2;
                Say(w == 2 ? "THE MACHINE GUN!" : "THE ROTARY GUN!");
                return true;
            }
            case ThingKind.Medal:
                LivesWon++;
                p.Health = Player.MaxHealth;
                p.Ammo = Math.Min(Player.MaxAmmo, p.Ammo + 25);
                p.Grin = 2;
                Heard.Add(Sfx.ExtraLife);
                Say("A MEDAL: AN EXTRA LIFE!", 2);
                return true;
        }
        return false;
    }

    public static int TreasureValue(ThingKind k) => k switch
    {
        ThingKind.Candlestick => 100, ThingKind.Goblet => 500, ThingKind.Casket => 1000, ThingKind.Crown => 5000, _ => 0,
    };

    public static string TreasureName(ThingKind k) => k switch
    {
        ThingKind.Candlestick => "A SILVER CANDLESTICK", ThingKind.Goblet => "A GOLD GOBLET", ThingKind.Casket => "A CASKET OF JEWELS",
        _ => "A JEWELLED CROWN",
    };

    // ───────────────────────────── the guards ─────────────────────────────

    /// <summary>
    /// Walking distances (in squares) from the player's square to every square, through doors that are open or
    /// that a guard may open (plain ones), so guards come round by the way a person would.
    /// </summary>
    private void BuildFlow()
    {
        for (int y = 0; y < Map.Height; y++)
            for (int x = 0; x < Map.Width; x++) _flow[x, y] = -1;
        int px = (int)Player.X, py = (int)Player.Y;
        if (!Map.Inside(px, py)) return;
        var q = new Queue<(int, int)>();
        _flow[px, py] = 0;
        q.Enqueue((px, py));
        while (q.Count > 0)
        {
            var (x, y) = q.Dequeue();
            foreach (var (nx, ny) in new[] { (x + 1, y), (x - 1, y), (x, y + 1), (x, y - 1) })
            {
                if (!Map.Inside(nx, ny) || _flow[nx, ny] >= 0 || !Walkable(nx, ny)) continue;
                _flow[nx, ny] = _flow[x, y] + 1;
                q.Enqueue((nx, ny));
            }
        }
    }

    private bool Walkable(int x, int y)
    {
        var c = Map[x, y];
        if (c == Cell.Floor) return !Things.Any(t => t.Blocks && (int)t.X == x && (int)t.Y == y);
        if (c == Cell.Door) return true;
        if (Map.IsDoor(c)) return Map.DoorAt(x, y)!.Open > 0.5;
        return false;
    }

    public int FlowAt(double x, double y)
    {
        int cx = (int)x, cy = (int)y;
        return Map.Inside(cx, cy) ? _flow[cx, cy] : -1;
    }

    /// <summary>Whether a guard has a clear line to the player, near enough to make him out.</summary>
    public bool Sees(Enemy e)
    {
        double dx = Player.X - e.X, dy = Player.Y - e.Y, d = Math.Sqrt(dx * dx + dy * dy);
        if (d > 20) return false;
        return Raycaster.LineOfSight(Map, e.X, e.Y, Player.X, Player.Y);
    }

    /// <summary>
    /// Whether a guard at his post notices the player: in sight and in front of him (the half he faces), or close
    /// enough to hear the breathing.
    /// </summary>
    public bool Notices(Enemy e)
    {
        if (!Sees(e)) return false;
        double dx = Player.X - e.X, dy = Player.Y - e.Y, d = Math.Sqrt(dx * dx + dy * dy);
        if (d < 1.4) return true;
        return (dx * Math.Cos(e.Facing) + dy * Math.Sin(e.Facing)) / d > -0.05;
    }

    private double DistanceTo(Enemy e) => Math.Sqrt((Player.X - e.X) * (Player.X - e.X) + (Player.Y - e.Y) * (Player.Y - e.Y));

    private void Think(Enemy e, double dt)
    {
        e.Clock += dt;
        e.Moving = false;
        if (!e.Alive) return;
        e.Cooldown = Math.Max(0, e.Cooldown - dt);
        bool playerAlive = Player.Health > 0;
        switch (e.State)
        {
            case EnemyState.Idle:
                if (e.Patrol && e.Wake < 0) Beat(e, dt);
                if (e.Wake < 0 && playerAlive && Notices(e))
                    e.Wake = e.Kind switch
                    {
                        EnemyKind.Baron => 0.1, EnemyKind.Officer => 0.1 + _random.NextDouble() * 0.2, EnemyKind.Hound => 0.15 + _random.NextDouble() * 0.25,
                        EnemyKind.IronGuard => 0.2 + _random.NextDouble() * 0.3, _ => 0.3 + _random.NextDouble() * 0.5,
                    } * ReactScale[Skill];
                if (e.Wake >= 0 && (e.Wake -= dt) < 0)
                {
                    SetState(e, EnemyState.Chase);
                    e.Cooldown = (0.3 + _random.NextDouble() * 0.5) * ReactScale[Skill];
                    Heard.Add(e.Kind switch
                    {
                        EnemyKind.Hound => Sfx.HoundAlert, EnemyKind.IronGuard => Sfx.IronAlert, EnemyKind.Officer => Sfx.OfficerAlert,
                        EnemyKind.Baron => Sfx.BaronAlert, _ => Sfx.SentryAlert,
                    });
                }
                break;
            case EnemyState.Pain:
                if ((e.Timer -= dt) <= 0) SetState(e, EnemyState.Chase);
                break;
            case EnemyState.Chase:
                if (!playerAlive) break;
                if (e.Kind == EnemyKind.Hound)
                {
                    if (DistanceTo(e) < 0.95 && e.Cooldown <= 0)
                    {
                        e.Cooldown = 0.7;
                        Heard.Add(Sfx.Bite);
                        if (_random.NextDouble() < 0.8) HurtPlayer(_random.Next(4, 11), e);
                    }
                }
                else if (e.Cooldown <= 0 && DistanceTo(e) < 14 && Sees(e))
                {
                    SetState(e, EnemyState.Aim);
                    Face(e);
                    e.Timer = e.Kind switch { EnemyKind.Officer => 0.2, EnemyKind.Baron => 0.5, EnemyKind.IronGuard => 0.35, _ => 0.45 } * ReactScale[Skill];
                    e.Shots = e.Kind switch { EnemyKind.IronGuard => 3, EnemyKind.Baron => 5, _ => 1 };
                    break;
                }
                Walk(e, dt);
                break;
            case EnemyState.Aim:
                Face(e);
                if ((e.Timer -= dt) <= 0)
                {
                    SetState(e, EnemyState.Fire);
                    e.Timer = BurstGap(e);
                    EnemyShot(e);
                }
                break;
            case EnemyState.Fire:
                if ((e.Timer -= dt) <= 0)
                {
                    if (--e.Shots > 0) { e.Timer = BurstGap(e); e.Clock = 0; EnemyShot(e); }
                    else
                    {
                        SetState(e, EnemyState.Chase);
                        e.Cooldown = (e.Kind switch { EnemyKind.Officer => 0.6, EnemyKind.Baron => 1.3, _ => 1.0 } + _random.NextDouble() * 1.2) * ReactScale[Skill];
                    }
                }
                break;
        }
    }

    private static double BurstGap(Enemy e) => e.Kind is EnemyKind.IronGuard or EnemyKind.Baron ? 0.12 : 0.2;

    private void Face(Enemy e) => e.Facing = Math.Atan2(Player.Y - e.Y, Player.X - e.X);

    private static void SetState(Enemy e, EnemyState s)
    {
        e.State = s;
        e.Clock = 0;
    }

    private void EnemyShot(Enemy e)
    {
        Heard.Add(Sfx.EnemyShot);
        if (!Sees(e)) return;
        double d = DistanceTo(e);
        // A long burst sprays: each round of it is less likely to find you.
        double chance = Math.Clamp(0.85 - d * 0.06, 0.1, 0.85) * (Player.Running ? 0.7 : 1) * (e.Kind == EnemyKind.Baron ? 0.7 : 1);
        if (_random.NextDouble() < chance)
            HurtPlayer(e.Kind switch
            {
                EnemyKind.IronGuard => _random.Next(3, 9), EnemyKind.Baron => _random.Next(3, 10), _ => _random.Next(3, 12),
            }, e);
    }

    private void HurtPlayer(int amount, Enemy from)
    {
        if (Invulnerable || Player.Health <= 0) return;
        int hit = Math.Max(1, (int)Math.Round(amount * HitScale[Skill]));
        Player.Health = Math.Max(0, Player.Health - hit);
        Player.Hurt = Math.Min(1, Player.Hurt + 0.5);
        double rel = Math.IEEERemainder(Math.Atan2(from.Y - Player.Y, from.X - Player.X) - Player.Angle, Math.Tau);
        Player.HitFrom = Math.Abs(rel) < 0.5 ? 0 : Math.Sign(rel);
        Heard.Add(Player.Health > 0 ? Sfx.PlayerHurt : Sfx.PlayerDie);
    }

    /// <summary>A guard on his beat: on along the way he faces, and about-turn at anything in the way.</summary>
    private void Beat(Enemy e, double dt)
    {
        double step = e.BeatSpeed * dt;
        double nx = e.X + Math.Cos(e.Facing) * step, ny = e.Y + Math.Sin(e.Facing) * step;
        // Look a little way ahead, so he turns before he's nose to the wall.
        double ax = e.X + Math.Cos(e.Facing) * (e.Radius + 0.25), ay = e.Y + Math.Sin(e.Facing) * (e.Radius + 0.25);
        int cx = (int)Math.Floor(ax), cy = (int)Math.Floor(ay);
        bool stop = Map[cx, cy] != Cell.Floor || Blocked(nx, ny, e.Radius * 0.8) || Enemies.Any(o => o != e && o.Alive && Math.Abs(o.X - ax) < 0.5 && Math.Abs(o.Y - ay) < 0.5);
        if (stop)
        {
            e.Facing = Math.IEEERemainder(e.Facing + Math.PI, Math.Tau);
            return;
        }
        e.X = nx;
        e.Y = ny;
        e.Stride += step;
        e.Moving = true;
    }

    /// <summary>One step toward the player down the walking distances, opening plain doors on the way.</summary>
    private void Walk(Enemy e, double dt)
    {
        int cx = (int)e.X, cy = (int)e.Y;
        double tx, ty;
        // Close and in sight: straight at the player (to a polite distance).
        double near = e.Kind == EnemyKind.Hound ? 0.7 : 2.5;
        if (DistanceTo(e) < 4 && Sees(e))
        {
            if (DistanceTo(e) < near) { Face(e); return; }
            tx = Player.X;
            ty = Player.Y;
        }
        else
        {
            int best = FlowAt(e.X, e.Y), bx = cx, by = cy;
            foreach (var (nx, ny) in new[] { (cx + 1, cy), (cx - 1, cy), (cx, cy + 1), (cx, cy - 1) })
            {
                if (!Map.Inside(nx, ny)) continue;
                int f = _flow[nx, ny];
                if (f >= 0 && (best < 0 || f < best)) { best = f; bx = nx; by = ny; }
            }
            if (bx == cx && by == cy) return;
            if (Map.DoorAt(bx, by) is { } door && door.Open < 0.9)
            {
                if (door.Kind == Cell.Door) OpenDoor(door);
                return;
            }
            tx = bx + 0.5;
            ty = by + 0.5;
        }
        double dx = tx - e.X, dy = ty - e.Y, len = Math.Sqrt(dx * dx + dy * dy);
        if (len < 1e-4) return;
        double step = e.Speed * dt;
        double x = e.X, y = e.Y;
        Slide(ref x, ref y, dx / len * step, dy / len * step, e.Radius * 0.8);
        e.Stride += Math.Abs(x - e.X) + Math.Abs(y - e.Y);
        e.Moving = x != e.X || y != e.Y;
        e.X = x;
        e.Y = y;
        e.Facing = Math.Atan2(dy, dx);
    }

    /// <summary>For tests: puts the player somewhere, facing a way.</summary>
    public void Place(double x, double y, double angle)
    {
        Player.X = x;
        Player.Y = y;
        Player.Angle = angle;
        BuildFlow();
    }
}
