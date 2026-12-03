namespace AVAWolf3D.Engine;

/// <summary>What fills a square of the map.</summary>
public enum Cell
{
    Floor,
    /// <summary>The floor's own wall.</summary>
    Wall,
    /// <summary>The same wall dressed up: a banner, a portrait, a rack.</summary>
    Feature,
    /// <summary>The floor's second wall, round some of its rooms.</summary>
    Alt,
    /// <summary>A secret: a wall that slides back when pushed. It looks like the walls beside it.</summary>
    Push,
    Door,
    GoldDoor,
    SilverDoor,
    /// <summary>The lift's lever: pull it to finish the floor.</summary>
    Lift,
}

/// <summary>The look of a floor: its walls, and the colours of its floor and ceiling.</summary>
public enum Look { Dungeon, Stone, Wood, Brick, Iron }

public enum ThingKind
{
    Food, FirstAid, Clip, MachineGun, RotaryGun, Medal,
    Candlestick, Goblet, Casket, Crown,
    GoldKey, SilverKey,
    // In the way:
    Pillar, Table, Armour, Barrel, Plant,
    // Just for looks:
    Lamp, Bones, Puddle,
}

public enum EnemyKind { Sentry, Hound, IronGuard, Officer, Baron }

/// <summary>
/// Where a guard starts: the square, which way he faces, whether he walks a beat, and the lowest difficulty
/// (0 to 3) he turns up at.
/// </summary>
public sealed record Post(int X, int Y, EnemyKind Kind, double Facing, bool Patrol = false, int Skill = 0);

/// <summary>Something lying on (or hanging over) a square.</summary>
public sealed record Item(int X, int Y, ThingKind Kind);

/// <summary>
/// One floor of the castle. <see cref="Rows"/> is the map, a character a square: walls <c>#</c> (the floor's own),
/// <c>B</c> (dressed), <c>X</c> (its second kind), <c>P</c> a secret push wall, <c>L</c> the lift's lever; doors
/// <c>D</c>, <c>G</c> (gold key) and <c>S</c> (silver key); <c>@</c> the start; anything else is floor.
/// </summary>
public sealed record LevelPlan(string Name, Look Look, double StartAngle, string[] Rows, IReadOnlyList<Item> Items,
    IReadOnlyList<Post> Posts, int Par)
{
    public int Width => Rows[0].Length;
    public int Height => Rows.Length;
}

/// <summary>
/// The nine floors of Wolf Castle. The first eight are built by <see cref="Generate"/> from a fixed seed each, so
/// they're the same every game: rooms split off one another, doors between them, a locked wing or two, secret rooms
/// behind push walls, and guards at their posts. The ninth, the Baron's hall, is laid out by hand.
/// </summary>
public static class Castle
{
    public const int FloorCount = 9;

    public static readonly (string Name, Look Look)[] Floors =
    [
        ("THE CELLS", Look.Dungeon),
        ("THE GUARDROOMS", Look.Stone),
        ("THE KITCHENS", Look.Brick),
        ("THE GREAT HALL", Look.Wood),
        ("THE BARRACKS", Look.Brick),
        ("THE LIBRARY", Look.Wood),
        ("THE ARMOURY", Look.Iron),
        ("THE BARON'S QUARTERS", Look.Stone),
        ("THE BARON'S HALL", Look.Stone),
    ];

    private static readonly LevelPlan?[] Cache = new LevelPlan?[FloorCount];
    private static readonly Lock Gate = new();

    /// <summary>Floor <paramref name="index"/> (from 0), the same every time.</summary>
    public static LevelPlan Floor(int index)
    {
        lock (Gate)
            return Cache[index] ??= index == FloorCount - 1 ? BaronsHall() : Generate(index, 7919 * (index + 3));
    }

    // ───────────────────────────── the generator ─────────────────────────────

    private sealed class Room
    {
        public int X, Y, W, H, Id;
        public int Parent = -1, Depth, DoorX, DoorY;
        public readonly List<int> Children = [];
        public Region Region = Region.Main;
        public bool Alt;
        public int Area => W * H;
        public bool Contains(int x, int y) => x >= X && x < X + W && y >= Y && y < Y + H;
        public (double X, double Y) Centre => (X + W / 2.0, Y + H / 2.0);
    }

    private enum Region { Main, Silver, Exit, Secret }

    /// <summary>A place a door could go between two rooms that share a wall.</summary>
    private sealed record Link(int A, int B, List<(int X, int Y)> Spots);

    private const int MinSide = 3, MaxSide = 10;

    public static LevelPlan Generate(int floor, int seed)
    {
        for (int attempt = 0; ; attempt++)
            if (TryGenerate(floor, seed + attempt * 104729) is { } plan) return plan;
    }

    private static LevelPlan? TryGenerate(int floor, int seed)
    {
        var rng = new Random(seed);
        int w = 30 + floor * 2, h = 28 + floor * 2;
        var g = new char[w, h];
        for (int y = 0; y < h; y++)
            for (int x = 0; x < w; x++) g[x, y] = '#';

        var rooms = new List<Room>();
        void Split(int x, int y, int rw, int rh)
        {
            bool canX = rw >= 2 * MinSide + 1, canY = rh >= 2 * MinSide + 1;
            bool want = rw > MaxSide || rh > MaxSide || rw * rh > 36 && rng.NextDouble() < 0.55;
            if (!want || !canX && !canY)
            {
                rooms.Add(new Room { X = x, Y = y, W = rw, H = rh, Id = rooms.Count });
                return;
            }
            bool across = canX && (!canY || rw > rh || rw == rh && rng.Next(2) == 0);
            if (across)
            {
                int s = x + MinSide + rng.Next(rw - 2 * MinSide);
                Split(x, y, s - x, rh);
                Split(s + 1, y, x + rw - s - 1, rh);
            }
            else
            {
                int s = y + MinSide + rng.Next(rh - 2 * MinSide);
                Split(x, y, rw, s - y);
                Split(x, s + 1, rw, y + rh - s - 1);
            }
        }
        Split(1, 1, w - 2, h - 2);
        foreach (var r in rooms)
            for (int y = r.Y; y < r.Y + r.H; y++)
                for (int x = r.X; x < r.X + r.W; x++) g[x, y] = '.';

        // Which rooms share a wall, and where a door could go in it.
        var links = new List<Link>();
        for (int i = 0; i < rooms.Count; i++)
            for (int j = 0; j < rooms.Count; j++)
            {
                if (i == j) continue;
                Room a = rooms[i], b = rooms[j];
                var spots = new List<(int, int)>();
                if (a.X + a.W + 1 == b.X)
                {
                    int lo = Math.Max(a.Y, b.Y), hi = Math.Min(a.Y + a.H, b.Y + b.H) - 1;
                    for (int y = lo; y <= hi; y++) if (hi - lo < 2 || y > lo && y < hi) spots.Add((a.X + a.W, y));
                }
                if (a.Y + a.H + 1 == b.Y)
                {
                    int lo = Math.Max(a.X, b.X), hi = Math.Min(a.X + a.W, b.X + b.W) - 1;
                    for (int x = lo; x <= hi; x++) if (hi - lo < 2 || x > lo && x < hi) spots.Add((x, a.Y + a.H));
                }
                if (spots.Count > 0) links.Add(new Link(i, j, spots));
            }
        Link? LinkOf(int a, int b) => links.FirstOrDefault(l => l.A == a && l.B == b || l.A == b && l.B == a);

        // The start: the room in a corner picked by the seed.
        var corner = (X: rng.Next(2) == 0 ? 1 : w - 2, Y: rng.Next(2) == 0 ? 1 : h - 2);
        var start = rooms.First(r => r.Contains(corner.X, corner.Y));

        // A random spanning tree from the start: every room reachable, one way in to each.
        var inTree = new HashSet<int> { start.Id };
        var frontier = new List<Link>(links.Where(l => l.A == start.Id));
        while (frontier.Count > 0)
        {
            var l = frontier[rng.Next(frontier.Count)];
            frontier.Remove(l);
            if (inTree.Contains(l.B)) continue;
            var child = rooms[l.B];
            child.Parent = l.A;
            child.Depth = rooms[l.A].Depth + 1;
            rooms[l.A].Children.Add(l.B);
            inTree.Add(l.B);
            frontier.AddRange(links.Where(n => n.A == l.B && !inTree.Contains(n.B)));
        }
        if (inTree.Count != rooms.Count) return null;

        // Each tree link gets its door now, so the secret rooms and the lift can be judged by where it is.
        foreach (var r in rooms.Where(r => r.Parent >= 0))
        {
            var spots = LinkOf(r.Parent, r.Id)!.Spots;
            (r.DoorX, r.DoorY) = spots[rng.Next(spots.Count)];
        }

        bool IsLeaf(Room r) => r.Children.Count == 0 && r != start;
        IEnumerable<Room> Subtree(Room r) => new[] { r }.Concat(r.Children.SelectMany(c => Subtree(rooms[c])));

        // The exit: the deepest dead end that has a wall for the lift with nothing behind it.
        Room? exit = null;
        (int X, int Y) lift = default;
        foreach (var r in rooms.Where(IsLeaf).OrderByDescending(r => r.Depth).ThenBy(r => r.Area))
        {
            var spot = LiftSpot(g, r, w, h, rng);
            if (spot == null) continue;
            exit = r;
            lift = spot.Value;
            break;
        }
        if (exit == null) return null;
        exit.Region = Region.Exit;

        // Secret rooms: dead ends deep enough behind their door for the wall to slide two squares in.
        int wantSecrets = Math.Min(1 + floor / 2, 4);
        var secrets = new List<(Room Room, int Dx, int Dy)>();
        foreach (var r in rooms.Where(r => IsLeaf(r) && r != exit && r.Parent != start.Id).OrderBy(_ => rng.Next()))
        {
            if (secrets.Count >= wantSecrets) break;
            var (dx, dy) = Inward(r);
            if (!r.Contains(r.DoorX + dx * 2, r.DoorY + dy * 2)) continue;
            r.Region = Region.Secret;
            secrets.Add((r, dx, dy));
        }

        // The silver wing: a branch of the tree behind a silver door, holding the gold key.
        Room? silverDoor = null;
        if (floor > 0)
        {
            var candidates = rooms.Where(r => r.Parent >= 0 && r != exit && r.Region == Region.Main && r.Parent != start.Id)
                .Select(r => (Room: r, Wing: Subtree(r).ToList()))
                .Where(c => c.Wing.All(x => x != exit) && c.Wing.Count(x => x.Region == Region.Main) is >= 2 && c.Wing.Count <= rooms.Count / 3)
                .OrderByDescending(c => c.Room.Depth).ToList();
            if (candidates.Count > 0)
            {
                var pick = candidates[rng.Next(Math.Min(3, candidates.Count))];
                silverDoor = pick.Room;
                foreach (var r in pick.Wing.Where(r => r.Region == Region.Main)) r.Region = Region.Silver;
            }
        }

        // Doors: the tree's, then a few more for loops, within a region only, so no lock can be walked round.
        foreach (var r in rooms.Where(r => r.Parent >= 0))
            g[r.DoorX, r.DoorY] = r == exit ? 'G' : r == silverDoor ? 'S' : r.Region == Region.Secret ? 'P' : 'D';
        foreach (var l in links.Where(l => l.A < l.B))
        {
            Room a = rooms[l.A], b = rooms[l.B];
            if (a.Parent == b.Id || b.Parent == a.Id) continue;
            if (a.Region != b.Region || a.Region is Region.Exit or Region.Secret) continue;
            if (rng.NextDouble() > 0.3) continue;
            var spot = l.Spots[rng.Next(l.Spots.Count)];
            if (NextToDoor(g, spot.X, spot.Y)) continue;
            g[spot.X, spot.Y] = 'D';
        }
        // Doors side by side would hang badly: drop any plain door with a door beside it.
        for (int y = 1; y < h - 1; y++)
            for (int x = 1; x < w - 1; x++)
                if (g[x, y] == 'D' && NextToDoor(g, x, y) && IsLoopDoor(rooms, x, y)) g[x, y] = '#';
        g[lift.X, lift.Y] = 'L';

        // Walls: a few rooms in the floor's second kind, and dressed walls here and there.
        foreach (var r in rooms) r.Alt = rng.NextDouble() < 0.22;
        for (int y = 0; y < h; y++)
            for (int x = 0; x < w; x++)
            {
                if (g[x, y] != '#') continue;
                var beside = Neighbours(x, y).Where(n => n.X >= 0 && n.Y >= 0 && n.X < w && n.Y < h && !IsWallChar(g[n.X, n.Y]))
                    .Select(n => rooms.FirstOrDefault(r => r.Contains(n.X, n.Y))).Where(r => r != null).Distinct().ToList();
                if (beside.Count == 0) continue;
                if (beside.All(r => r!.Alt)) g[x, y] = 'X';
                else if (rng.NextDouble() < 0.08 && !NextToDoor(g, x, y) && !Neighbours(x, y).Any(n => InGrid(n, w, h) && g[n.X, n.Y] is 'L' or 'P')) g[x, y] = 'B';
            }

        // What can't have anything standing in it: by doors, the start, and the push walls' tracks.
        var reserved = new HashSet<(int, int)>();
        for (int y = 0; y < h; y++)
            for (int x = 0; x < w; x++)
                if (g[x, y] is 'D' or 'G' or 'S' or 'P' or 'L')
                    foreach (var n in Neighbours(x, y)) reserved.Add(n);
        foreach (var (r, dx, dy) in secrets)
            for (int k = 1; k <= 3; k++) reserved.Add((r.DoorX + dx * k, r.DoorY + dy * k));
        var (sx, sy) = ((int)start.Centre.X, (int)start.Centre.Y);
        foreach (var n in Neighbours(sx, sy).Append((sx, sy))) reserved.Add(n);

        var items = new List<Item>();
        var taken = new HashSet<(int, int)>();
        var blocked = new HashSet<(int, int)>();
        bool Free((int X, int Y) c) => g[c.X, c.Y] == '.' && !reserved.Contains(c) && !taken.Contains(c);
        (int X, int Y)? Spot(Room r, Func<(int X, int Y), bool>? ok = null)
        {
            var cells = Cells(r).Where(c => Free(c) && (ok == null || ok(c))).ToList();
            return cells.Count == 0 ? null : cells[rng.Next(cells.Count)];
        }
        void Put(Room r, ThingKind k, Func<(int X, int Y), bool>? ok = null)
        {
            if (Spot(r, ok) is not { } c) return;
            items.Add(new Item(c.X, c.Y, k));
            taken.Add(c);
        }
        // Something in the way, but only where every square of the floor can still be reached.
        void Block(Room r, ThingKind k, (int X, int Y) c)
        {
            if (!Free(c)) return;
            blocked.Add(c);
            if (!AllReachable(g, blocked, sx, sy)) { blocked.Remove(c); return; }
            items.Add(new Item(c.X, c.Y, k));
            taken.Add(c);
        }

        var look = Floors[floor].Look;
        foreach (var r in rooms)
        {
            // Furniture first, then what's lying about.
            if (r.W >= 6 && r.H >= 6 && rng.NextDouble() < 0.6)
                foreach (var (px, py) in new[] { (r.X + 1, r.Y + 1), (r.X + r.W - 2, r.Y + 1), (r.X + 1, r.Y + r.H - 2), (r.X + r.W - 2, r.Y + r.H - 2) })
                    Block(r, ThingKind.Pillar, (px, py));
            if (r.W >= 4 && r.H >= 4 && r.Region != Region.Secret && rng.NextDouble() < 0.45)
                Block(r, ThingKind.Table, ((int)r.Centre.X, (int)r.Centre.Y));
            var along = look switch
            {
                Look.Dungeon => ThingKind.Barrel, Look.Brick => rng.Next(2) == 0 ? ThingKind.Barrel : ThingKind.Plant,
                Look.Wood => ThingKind.Plant, _ => ThingKind.Armour,
            };
            if (r.W >= 4 && r.H >= 4)
                for (int i = 0; i < r.Area / 14; i++)
                    if (Spot(r, c => OnEdge(r, c)) is { } c) Block(r, along, c);
            for (int y = r.Y + 1; y < r.Y + r.H; y += 3)
                for (int x = r.X + 1; x < r.X + r.W; x += 3)
                    if (Free((x, y)) && rng.NextDouble() < 0.7) { items.Add(new Item(x, y, ThingKind.Lamp)); taken.Add((x, y)); }
            if (look == Look.Dungeon && rng.NextDouble() < 0.4) Put(r, ThingKind.Bones);
            if (rng.NextDouble() < 0.15) Put(r, ThingKind.Puddle);

            if (r.Region == Region.Secret)
            {
                for (int i = 0, n = 2 + rng.Next(3); i < n; i++) Put(r, Treasure(rng, rich: true));
                Put(r, ThingKind.Clip);
                Put(r, rng.Next(2) == 0 ? ThingKind.FirstAid : ThingKind.Clip);
                continue;
            }
            if (r == start) { Put(r, ThingKind.Clip); continue; }
            if (rng.NextDouble() < 0.35) for (int i = 0, n = 1 + rng.Next(2); i < n; i++) Put(r, Treasure(rng, rich: false));
            if (rng.NextDouble() < 0.22) Put(r, ThingKind.Food);
            if (rng.NextDouble() < 0.12) Put(r, ThingKind.FirstAid);
            if (rng.NextDouble() < 0.3) Put(r, ThingKind.Clip);
        }

        // The keys, the guns and the medal.
        var main = rooms.Where(r => r.Region == Region.Main && r != start).ToList();
        if (main.Count == 0) return null;
        Room Far(IEnumerable<Room> set) => set.OrderByDescending(r => r.Depth).First();
        if (silverDoor != null)
        {
            var wing = rooms.Where(r => r.Region == Region.Silver).ToList();
            Put(Far(wing), ThingKind.GoldKey);
            Put(Far(main), ThingKind.SilverKey);
        }
        else Put(Far(main), ThingKind.GoldKey);
        if (floor <= 4 || rng.NextDouble() < 0.5) Put(main[rng.Next(main.Count)], ThingKind.MachineGun);
        if (floor is 5 or 7) Put(Far(main), ThingKind.RotaryGun);
        if (secrets.Count > 0)
        {
            if (floor == 3) Put(secrets[0].Room, ThingKind.RotaryGun);
            if (floor % 2 == 1 || rng.NextDouble() < 0.4) Put(secrets[^1].Room, ThingKind.Medal);
        }
        if (!items.Any(i => i.Kind == ThingKind.GoldKey) || silverDoor != null && !items.Any(i => i.Kind == ThingKind.SilverKey)) return null;

        // The guards: by the room's size and the floor, with more at the harder difficulties.
        var posts = new List<Post>();
        foreach (var r in rooms)
        {
            if (r == start || r.Id == start.Children.FirstOrDefault(-1) && r.Area < 20) continue;
            double per = r.Region == Region.Secret ? 40 : 21 - Math.Min(6, floor * 0.8);
            int n = (int)(r.Area / per + rng.NextDouble());
            if (r.Region == Region.Exit) n = Math.Max(n, 1);
            // The ones that turn up at the harder difficulties only.
            var skills = Enumerable.Range(0, n).Select(i => i > 0 && rng.Next(3) == 0 ? 1 : 0).ToList();
            if (r.Region != Region.Secret && rng.NextDouble() < 0.3) skills.Add(2);
            if (r.Region != Region.Secret && rng.NextDouble() < 0.3) skills.Add(3);
            foreach (int skill in skills)
            {
                if (Spot(r) is not { } c) break;
                var kind = Pick(rng, floor);
                bool patrol = kind != EnemyKind.Officer && Math.Max(r.W, r.H) >= 5 && rng.NextDouble() < 0.3;
                double facing;
                if (patrol) facing = r.W >= r.H ? (rng.Next(2) == 0 ? 0 : Math.PI) : (rng.Next(2) == 0 ? Math.PI / 2 : -Math.PI / 2);
                else
                {
                    // Facing the way in, more or less.
                    var (ex, ey) = r.Parent >= 0 ? (r.DoorX + 0.5, r.DoorY + 0.5) : r.Centre;
                    facing = Math.Atan2(ey - (c.Y + 0.5), ex - (c.X + 0.5));
                    if (Math.Abs(ey - c.Y - 0.5) + Math.Abs(ex - c.X - 0.5) < 0.6) facing = rng.NextDouble() * Math.Tau;
                }
                posts.Add(new Post(c.X, c.Y, kind, facing, patrol, skill));
                taken.Add(c);
            }
        }

        g[sx, sy] = '@';
        var rows = new string[h];
        for (int y = 0; y < h; y++)
            rows[y] = new string(Enumerable.Range(0, w).Select(x => g[x, y]).ToArray());
        double face = start.Children.Count > 0 ? Math.Atan2(rooms[start.Children[0]].DoorY + 0.5 - (sy + 0.5), rooms[start.Children[0]].DoorX + 0.5 - (sx + 0.5)) : 0;
        face = Math.Round(face / (Math.PI / 2)) * (Math.PI / 2);
        return new LevelPlan(Floors[floor].Name, Floors[floor].Look, face, rows, items, posts, 60 + rooms.Count * 7);
    }

    private static EnemyKind Pick(Random rng, int floor)
    {
        double r = rng.NextDouble();
        if (floor == 0) return r < 0.8 ? EnemyKind.Sentry : EnemyKind.Hound;
        if (floor == 1) return r < 0.65 ? EnemyKind.Sentry : r < 0.85 ? EnemyKind.Hound : EnemyKind.IronGuard;
        if (floor == 2) return r < 0.55 ? EnemyKind.Sentry : r < 0.72 ? EnemyKind.Hound : r < 0.92 ? EnemyKind.IronGuard : EnemyKind.Officer;
        return r < 0.42 ? EnemyKind.Sentry : r < 0.55 ? EnemyKind.Hound : r < 0.8 ? EnemyKind.IronGuard : EnemyKind.Officer;
    }

    private static ThingKind Treasure(Random rng, bool rich)
    {
        double r = rng.NextDouble() + (rich ? 0.25 : 0);
        return r < 0.55 ? ThingKind.Candlestick : r < 0.85 ? ThingKind.Goblet : r < 1.12 ? ThingKind.Casket : ThingKind.Crown;
    }

    /// <summary>The way from a room's door into the room.</summary>
    private static (int Dx, int Dy) Inward(Room r) =>
        r.Contains(r.DoorX + 1, r.DoorY) ? (1, 0) : r.Contains(r.DoorX - 1, r.DoorY) ? (-1, 0) : r.Contains(r.DoorX, r.DoorY + 1) ? (0, 1) : (0, -1);

    /// <summary>A wall square of the room for the lift's lever: no door beside it and nothing but wall behind it.</summary>
    private static (int X, int Y)? LiftSpot(char[,] g, Room r, int w, int h, Random rng)
    {
        var spots = new List<(int, int)>();
        for (int x = r.X + 1; x < r.X + r.W - 1; x++)
        {
            spots.Add((x, r.Y - 1));
            spots.Add((x, r.Y + r.H));
        }
        for (int y = r.Y + 1; y < r.Y + r.H - 1; y++)
        {
            spots.Add((r.X - 1, y));
            spots.Add((r.X + r.W, y));
        }
        var ok = spots.Where(s =>
        {
            if (!InGrid(s, w, h) || g[s.Item1, s.Item2] != '#') return false;
            if (Math.Abs(s.Item1 - r.DoorX) + Math.Abs(s.Item2 - r.DoorY) < 3) return false;
            // Every square round it that isn't this room must be wall (or off the map).
            return Neighbours(s.Item1, s.Item2).All(n => !InGrid(n, w, h) || r.Contains(n.X, n.Y) || g[n.X, n.Y] == '#');
        }).ToList();
        return ok.Count == 0 ? null : ok[rng.Next(ok.Count)];
    }

    private static bool IsWallChar(char c) => c is '#' or 'B' or 'X' or 'L' or 'P';
    private static bool InGrid((int X, int Y) c, int w, int h) => c.X >= 0 && c.Y >= 0 && c.X < w && c.Y < h;
    private static IEnumerable<(int X, int Y)> Neighbours(int x, int y) => [(x + 1, y), (x - 1, y), (x, y + 1), (x, y - 1)];
    private static IEnumerable<(int X, int Y)> Cells(Room r)
    {
        for (int y = r.Y; y < r.Y + r.H; y++)
            for (int x = r.X; x < r.X + r.W; x++) yield return (x, y);
    }
    private static bool OnEdge(Room r, (int X, int Y) c) => c.X == r.X || c.Y == r.Y || c.X == r.X + r.W - 1 || c.Y == r.Y + r.H - 1;

    private static bool NextToDoor(char[,] g, int x, int y) =>
        Neighbours(x, y).Any(n => n.X >= 0 && n.Y >= 0 && n.X < g.GetLength(0) && n.Y < g.GetLength(1) && g[n.X, n.Y] is 'D' or 'G' or 'S' or 'P');

    /// <summary>Whether the plain door here is an extra one (not on the tree), and so can go.</summary>
    private static bool IsLoopDoor(List<Room> rooms, int x, int y) => !rooms.Any(r => r.Parent >= 0 && r.DoorX == x && r.DoorY == y);

    /// <summary>Whether every open square can be walked to from the start, doors and push walls counting as open.</summary>
    private static bool AllReachable(char[,] g, HashSet<(int, int)> blocked, int sx, int sy)
    {
        int w = g.GetLength(0), h = g.GetLength(1);
        bool Open((int X, int Y) c) => !blocked.Contains(c) && g[c.X, c.Y] is not ('#' or 'B' or 'X' or 'L');
        var seen = new HashSet<(int, int)> { (sx, sy) };
        var q = new Queue<(int X, int Y)>();
        q.Enqueue((sx, sy));
        while (q.Count > 0)
        {
            var c = q.Dequeue();
            foreach (var n in Neighbours(c.X, c.Y))
                if (InGrid(n, w, h) && Open(n) && seen.Add(n)) q.Enqueue(n);
        }
        for (int y = 0; y < h; y++)
            for (int x = 0; x < w; x++)
                if (Open((x, y)) && !seen.Contains((x, y))) return false;
        return true;
    }

    // ───────────────────────────── the Baron's hall ─────────────────────────────

    /// <summary>The last floor, by hand: a guarded way in, the great hall where the Baron waits, and the lift beyond.</summary>
    private static LevelPlan BaronsHall()
    {
        const int w = 28, h = 30;
        var g = new char[w, h];
        for (int y = 0; y < h; y++)
            for (int x = 0; x < w; x++) g[x, y] = '#';
        void Carve(int x0, int y0, int x1, int y1)
        {
            for (int y = y0; y <= y1; y++)
                for (int x = x0; x <= x1; x++) g[x, y] = '.';
        }
        Carve(11, 1, 16, 3);   // the lift
        Carve(2, 5, 25, 16);   // the great hall
        Carve(8, 18, 19, 22);  // the antechamber
        Carve(2, 18, 6, 22);   // the guards' store, west
        Carve(21, 18, 25, 22); // the guards' store, east
        Carve(9, 24, 18, 28);  // the stair head, where you come in
        g[13, 0] = 'L';
        g[14, 0] = 'L';
        g[13, 4] = 'G';
        g[13, 17] = 'D';
        g[7, 20] = 'D';
        g[20, 20] = 'D';
        g[13, 23] = 'D';
        // Banners round the great hall.
        for (int x = 3; x <= 24; x += 4) { g[x, 4] = 'B'; g[x, 17] = g[x, 17] == '#' ? 'B' : g[x, 17]; }
        for (int y = 7; y <= 15; y += 4) { g[1, y] = 'B'; g[26, y] = 'B'; }
        g[11, 23] = 'B';
        g[15, 23] = 'B';
        g[13, 27] = '@';

        var items = new List<Item>();
        foreach (var (x, y) in new[] { (6, 8), (21, 8), (6, 13), (21, 13), (10, 10), (17, 10) }) items.Add(new Item(x, y, ThingKind.Pillar));
        foreach (var (x, y) in new[] { (9, 19), (18, 19), (9, 21), (18, 21) }) items.Add(new Item(x, y, ThingKind.Armour));
        foreach (var (x, y) in new[] { (7, 7), (13, 7), (20, 7), (7, 11), (13, 13), (20, 11), (7, 15), (20, 15), (13, 19), (13, 25), (11, 2), (16, 2) })
            items.Add(new Item(x, y, ThingKind.Lamp));
        items.AddRange([
            new(3, 19, ThingKind.FirstAid), new(5, 21, ThingKind.Clip), new(3, 21, ThingKind.Clip), new(5, 19, ThingKind.Food),
            new(22, 19, ThingKind.MachineGun), new(24, 21, ThingKind.Clip), new(22, 21, ThingKind.FirstAid), new(24, 19, ThingKind.Clip),
            new(10, 26, ThingKind.Clip), new(17, 26, ThingKind.Food),
            new(3, 6, ThingKind.Crown), new(24, 6, ThingKind.Casket), new(3, 15, ThingKind.Goblet), new(24, 15, ThingKind.Goblet),
            new(12, 2, ThingKind.Casket), new(15, 2, ThingKind.Casket),
        ]);
        const double N = -Math.PI / 2, S = Math.PI / 2, E = 0, W = Math.PI;
        var posts = new List<Post>
        {
            new(10, 20, EnemyKind.Sentry, S), new(17, 20, EnemyKind.Sentry, S), new(13, 21, EnemyKind.IronGuard, S), new(4, 6, EnemyKind.Sentry, E), new(23, 6, EnemyKind.Sentry, W),
            new(4, 20, EnemyKind.Hound, E, Skill: 1), new(23, 20, EnemyKind.Hound, W, Skill: 1),
            new(13, 9, EnemyKind.Baron, S),
            new(9, 8, EnemyKind.IronGuard, S, Skill: 1), new(18, 8, EnemyKind.IronGuard, S, Skill: 1),
            new(4, 12, EnemyKind.Officer, E, Skill: 2), new(23, 12, EnemyKind.Officer, W, Skill: 2),
            new(9, 14, EnemyKind.IronGuard, N, Skill: 3), new(18, 14, EnemyKind.IronGuard, N, Skill: 3),
            new(13, 2, EnemyKind.Officer, S, Skill: 3), new(10, 27, EnemyKind.Hound, E, Skill: 3),
        };
        var rows = new string[h];
        for (int y = 0; y < h; y++) rows[y] = new string(Enumerable.Range(0, w).Select(x => g[x, y]).ToArray());
        return new LevelPlan(Floors[^1].Name, Floors[^1].Look, N, rows, items, posts, 150);
    }
}
