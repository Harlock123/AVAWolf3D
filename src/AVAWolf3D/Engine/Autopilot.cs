namespace AVAWolf3D.Engine;

/// <summary>
/// A player that plays itself, for the demonstration (and for the test that every floor can be finished). It shoots
/// what it can see; otherwise it walks the shortest way to the treasure and supplies near its path, the next key it
/// needs, and at last the lift, opening doors as it comes to them. With nowhere else to go it hunts the nearest guard
/// (on the last floor, the Baron has the key). It plays through <see cref="Controls"/>, the same as a person.
/// </summary>
public sealed class Autopilot
{
    private int _frame;

    public Controls Next(World w)
    {
        _frame++;
        var p = w.Player;
        bool edge = _frame % 2 == 0;
        bool hold = p.Weapon is Weapon.MachineGun or Weapon.RotaryGun;

        // Something to shoot.
        var foe = w.Enemies.Where(e => e.Alive && Dist(p, e.X, e.Y) < 11 && Raycaster.LineOfSight(w.Map, p.X, p.Y, e.X, e.Y))
            .OrderBy(e => Dist(p, e.X, e.Y)).FirstOrDefault();
        if (foe != null)
        {
            double diff = Diff(Math.Atan2(foe.Y - p.Y, foe.X - p.X), p.Angle);
            double far = Dist(p, foe.X, foe.Y);
            int step = p.Weapon == Weapon.Knife ? (far > 0.9 && Math.Abs(diff) < 0.4 ? 1 : 0) : far < 1.2 ? -1 : 0;
            return new Controls(Move: step, Turn: Math.Abs(diff) > 0.03 ? Math.Sign(diff) : 0,
                Fire: Math.Abs(diff) < 0.1 && (edge || hold));
        }

        var path = Route(w);
        if (path == null || path.Count == 0) return new Controls(Turn: 1);
        var (nx, ny) = path.Count > 1 ? path[1] : path[0];
        int cx = (int)p.X, cy = (int)p.Y;

        // At the end of the road, with the lift next door: face it and pull the lever.
        if (path.Count == 1 || (nx == cx && ny == cy))
        {
            var lift = Neighbours(cx, cy).FirstOrDefault(n => w.Map[n.X, n.Y] == Cell.Lift);
            if (w.Map[lift.X, lift.Y] == Cell.Lift)
            {
                double d = Diff(Math.Atan2(lift.Y + 0.5 - p.Y, lift.X + 0.5 - p.X), p.Angle);
                return new Controls(Turn: Math.Abs(d) > 0.05 ? Math.Sign(d) : 0, Use: Math.Abs(d) < 0.3 && edge, Move: Math.Abs(d) < 0.3 ? 1 : 0);
            }
            return new Controls(Move: 1, Turn: _frame / 90 % 2 == 0 ? 1 : 0);
        }

        double want = Math.Atan2(ny + 0.5 - p.Y, nx + 0.5 - p.X);
        double turn = Diff(want, p.Angle);
        if (w.Map.DoorAt(nx, ny) is { } door && door.Open < 0.9)
            return new Controls(Turn: Math.Abs(turn) > 0.05 ? Math.Sign(turn) : 0, Use: Math.Abs(turn) < 0.5 && edge);
        return new Controls(Move: Math.Abs(turn) < 0.6 ? 1 : 0, Turn: Math.Abs(turn) > 0.04 ? Math.Sign(turn) : 0);
    }

    private static double Dist(Player p, double x, double y) => Math.Sqrt((p.X - x) * (p.X - x) + (p.Y - y) * (p.Y - y));

    private static double Diff(double a, double b) => Math.IEEERemainder(a - b, Math.Tau);

    private static IEnumerable<(int X, int Y)> Neighbours(int x, int y) => [(x + 1, y), (x - 1, y), (x, y + 1), (x, y - 1)];

    /// <summary>Whether the autopilot (holding these keys) can walk through a square.</summary>
    public static bool Passable(World w, int x, int y, bool gold, bool silver)
    {
        var c = w.Map[x, y];
        return c switch
        {
            Cell.Floor => !w.Things.Any(t => t.Blocks && (int)t.X == x && (int)t.Y == y),
            Cell.Door => true,
            Cell.GoldDoor => gold,
            Cell.SilverDoor => silver,
            _ => false,
        };
    }

    /// <summary>The squares from here to the next goal: supplies and treasure nearby, a key not yet held, the lift, or a guard.</summary>
    public static List<(int X, int Y)>? Route(World w)
    {
        var p = w.Player;
        int sx = (int)p.X, sy = (int)p.Y;
        var prev = new Dictionary<(int, int), (int, int)>();
        var dist = new Dictionary<(int, int), int> { [(sx, sy)] = 0 };
        var q = new Queue<(int, int)>();
        q.Enqueue((sx, sy));
        while (q.Count > 0)
        {
            var (x, y) = q.Dequeue();
            foreach (var n in Neighbours(x, y))
            {
                if (dist.ContainsKey(n) || !w.Map.Inside(n.X, n.Y) || !Passable(w, n.X, n.Y, p.GoldKey, p.SilverKey)) continue;
                dist[n] = dist[(x, y)] + 1;
                prev[n] = (x, y);
                q.Enqueue(n);
            }
        }

        (int, int)? goal = null;
        var keys = w.Things.Where(t => !t.Taken && t.Kind is ThingKind.GoldKey or ThingKind.SilverKey).Select(t => ((int)t.X, (int)t.Y)).Where(dist.ContainsKey);
        var near = w.Things.Where(t => !t.Taken && (t.Treasure || t.Kind is ThingKind.MachineGun or ThingKind.RotaryGun or ThingKind.Medal ||
                                                     t.Kind == ThingKind.Clip && p.Ammo < 40 ||
                                                     t.Kind is ThingKind.FirstAid or ThingKind.Food && p.Health < 70))
            .Select(t => ((int)t.X, (int)t.Y)).Where(c => dist.TryGetValue(c, out int d) && d <= 7);
        var lifts = dist.Keys.Where(c => Neighbours(c.Item1, c.Item2).Any(n => w.Map[n.X, n.Y] == Cell.Lift));
        var foes = w.Enemies.Where(e => e.Alive).Select(e => ((int)e.X, (int)e.Y)).Where(dist.ContainsKey);
        foreach (var set in new[] { near, keys, lifts, foes })
        {
            var best = set.OrderBy(c => dist[c]).Cast<(int, int)?>().FirstOrDefault();
            if (best != null) { goal = best; break; }
        }
        if (goal is not { } g) return null;
        var path = new List<(int X, int Y)> { g };
        while (path[^1] != (sx, sy)) path.Add(prev[path[^1]]);
        path.Reverse();
        return path;
    }
}
