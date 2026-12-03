using Avalonia.Controls;
using Avalonia.Headless;
using Avalonia.Headless.XUnit;
using Avalonia.Threading;
using AVAWolf3D.Engine;
using AVAWolf3D.Views;
using Controls = AVAWolf3D.Engine.Controls;

namespace AVAWolf3D.Tests;

/// <summary>
/// Draws the game in a real (headless) window at the moments worth showing. Set WOLF3D_SHOTS to a folder to save them
/// as PNGs: the README's screenshots come from here.
/// </summary>
public sealed class ScreenshotTests
{
    private static (Window W, GameCanvas Canvas, GameEngine G) Open(int seed = 5)
    {
        var g = new GameEngine(HighScoreTable.Load(Path.Combine(Path.GetTempPath(), "avawolf3d-ui-" + Guid.NewGuid().ToString("N"))), seed) { Silent = true };
        var canvas = new GameCanvas(g, new SoundManager(silent: true), startTimer: false);
        var w = new Window { Width = 1024, Height = 768, Content = canvas };
        w.Show();
        Pump();
        return (w, canvas, g);
    }

    private static void Pump()
    {
        for (int i = 0; i < 10; i++) Dispatcher.UIThread.RunJobs();
    }

    private static void Shot(Window w, GameCanvas c, string name)
    {
        c.InvalidateVisual();
        Pump();
        var frame = w.CaptureRenderedFrame();
        Assert.NotNull(frame);
        var dir = Environment.GetEnvironmentVariable("WOLF3D_SHOTS");
        if (string.IsNullOrEmpty(dir)) return;
        Directory.CreateDirectory(dir);
        frame.Save(Path.Combine(dir, $"AVAWolf3D-{name}.png"), Avalonia.Media.Imaging.PngBitmapEncoderOptions.Default);
    }

    private static readonly (int X, int Y)[] Ways = [(1, 0), (-1, 0), (0, 1), (0, -1), (1, 1), (-1, 1), (1, -1), (-1, -1)];

    /// <summary>Puts the player where he can see this guard from about <paramref name="dist"/> squares, from the side wanted.</summary>
    private static bool Face(World w, Enemy e, double dist, Func<double, bool>? fromAngle = null)
    {
        var spots = Ways.Select(d => (X: e.X + d.X * dist / Math.Sqrt(d.X * d.X + d.Y * d.Y), Y: e.Y + d.Y * dist / Math.Sqrt(d.X * d.X + d.Y * d.Y)))
            .Where(s => w.Map[(int)s.X, (int)s.Y] == Cell.Floor && !w.Blocked(s.X, s.Y, 0.25) && Raycaster.LineOfSight(w.Map, s.X, s.Y, e.X, e.Y))
            // Nothing right in front of the camera.
            .Where(s => !w.Enemies.Any(o => o != e && Math.Abs(o.X - s.X) + Math.Abs(o.Y - s.Y) < 1.8) &&
                        !w.Things.Any(t => !t.Taken && t.Kind != ThingKind.Lamp && Math.Abs(t.X - s.X) + Math.Abs(t.Y - s.Y) < 1.3))
            .Where(s => fromAngle == null || fromAngle(Math.IEEERemainder(Math.Atan2(s.Y - e.Y, s.X - e.X) - e.Facing, Math.Tau)))
            .ToList();
        if (spots.Count == 0) return false;
        var best = spots[0];
        w.Place(best.X, best.Y, Math.Atan2(e.Y - best.Y, e.X - best.X));
        return true;
    }

    /// <summary>A spot looking square at a wall of this kind from a few squares off, the room open around.</summary>
    private static void LookAt(World w, Cell wall, double min, double max, int skip = 0)
    {
        var spots = new List<(double X, double Y, double A)>();
        for (int y = 1; y < w.Map.Height - 1; y++)
            for (int x = 1; x < w.Map.Width - 1; x++)
            {
                if (w.Map[x, y] != Cell.Floor || w.Blocked(x + 0.5, y + 0.5, 0.3)) continue;
                foreach (var (dx, dy) in Ways.Take(4))
                {
                    var hit = Raycaster.Cast(w.Map, x + 0.5, y + 0.5, dx, dy);
                    if (hit.Cell != wall || hit.Distance < min || hit.Distance > max) continue;
                    // Room to the sides, so the picture isn't a corridor.
                    double l = Raycaster.Cast(w.Map, x + 0.5, y + 0.5, -dy, dx).Distance, r = Raycaster.Cast(w.Map, x + 0.5, y + 0.5, dy, -dx).Distance;
                    if (l + r < 4) continue;
                    spots.Add((x + 0.5, y + 0.5, Math.Atan2(dy, dx)));
                }
            }
        var s = spots[Math.Min(skip, spots.Count - 1)];
        w.Place(s.X, s.Y, s.A + 0.25);
    }

    [AvaloniaFact]
    public void The_title_and_the_difficulty()
    {
        var (w, c, g) = Open();
        g.Run(20);
        c.Advance(4.25);
        Shot(w, c, "title");
        g.Tick(start: true);
        g.Tick();
        g.Tick(new Controls(Move: -1));
        g.Tick();
        c.Advance(1);
        Shot(w, c, "skill");
    }

    [AvaloniaFact]
    public void The_floor_card()
    {
        var (w, c, g) = Open();
        g.Skill = 1;
        g.StartGame();
        g.Run(40);
        Shot(w, c, "intro");
    }

    /// <summary>A floor, from a spot that shows its dressed walls, with a guard at his post in view.</summary>
    [AvaloniaTheory]
    [InlineData(0, EnemyKind.Sentry, "cells")]
    [InlineData(3, EnemyKind.Officer, "hall")]
    [InlineData(6, EnemyKind.IronGuard, "armoury")]
    public void A_floor(int floor, EnemyKind kind, string name)
    {
        var (w, c, g) = Open(floor + 10);
        g.Go(floor, 2);
        var world = g.World;
        world.Invulnerable = true;
        var guard = world.Enemies.Where(e => e.Kind == kind && !e.Patrol).OrderBy(e => e.X)
            .First(e => Face(world, e, 4.2, a => Math.Abs(a) < 0.9) || Face(world, e, 3.2, a => Math.Abs(a) < 0.9));
        _ = guard;
        world.Player.Angle += 0.3;
        world.Player.Has[2] = true;
        world.Player.Weapon = Weapon.MachineGun;
        world.Player.Ammo = 44;
        c.Advance(0.3);
        Shot(w, c, name);
    }

    [AvaloniaFact]
    public void A_firefight()
    {
        var (w, c, g) = Open(3);
        g.Go(1, 1);
        var world = g.World;
        world.Invulnerable = true;
        var guard = world.Enemies.First(e => e.Kind == EnemyKind.Sentry && !e.Patrol && Face(world, e, 3.2, a => Math.Abs(a) < 0.8));
        for (int i = 0; i < 60 * 10 && !(guard.State == EnemyState.Fire && guard.Clock < 0.05); i++)
        {
            world.Place(world.Player.X, world.Player.Y, Math.Atan2(guard.Y - world.Player.Y, guard.X - world.Player.X) - 0.06);
            g.Tick();
        }
        world.Player.Hurt = 0.3;
        world.Player.SinceShot = 0.02;
        Shot(w, c, "firefight");
    }

    [AvaloniaFact]
    public void A_guard_on_his_beat()
    {
        var (w, c, g) = Open(4);
        // Walk the guards a little, then watch one on his beat from his side, unseen.
        for (int floor = 2; floor < Castle.FloorCount - 1; floor++)
        {
            g.Go(floor, 1);
            var world = g.World;
            world.Invulnerable = true;
            world.Place(1.5, 1.5, 0);
            for (int i = 0; i < 40; i++) g.Tick();
            var guard = world.Enemies.FirstOrDefault(e => e.Patrol && e.Kind is EnemyKind.Sentry or EnemyKind.IronGuard &&
                (Face(world, e, 3.0, a => Math.Abs(Math.Abs(a) - Math.PI / 2) < 0.4) || Face(world, e, 2.4, a => Math.Abs(Math.Abs(a) - Math.PI / 2) < 0.4)));
            if (guard == null) continue;
            g.Tick();
            g.Tick();
            Shot(w, c, "beat");
            return;
        }
        Assert.Fail("no guard on a beat to show");
    }

    [AvaloniaFact]
    public void A_secret()
    {
        var (w, c, g) = Open(6);
        // The first push wall with a clear view of it from back and to one side.
        for (int floor = 1; floor < Castle.FloorCount - 1; floor++)
        {
            g.Go(floor, 1);
            var world = g.World;
            world.Invulnerable = true;
            foreach (var e in world.Enemies) e.State = EnemyState.Dead;
            foreach (var push in world.Map.Pushes.ToList())
            {
                var near = new[] { (push.X + 1, push.Y), (push.X - 1, push.Y), (push.X, push.Y + 1), (push.X, push.Y - 1) }
                    .Where(n => world.Map[n.Item1, n.Item2] == Cell.Floor).ToList();
                foreach (var (x, y) in near)
                {
                    int dx = push.X - x, dy = push.Y - y, px = -dy, py = dx;
                    foreach (var (back, off) in new[] { (2.2, 1.1), (1.8, 0.9), (1.5, 0.7) })
                        foreach (int side in new[] { 1, -1 })
                        {
                            double bx = x + 0.5 - dx * back + px * side * off, by = y + 0.5 - dy * back + py * side * off;
                            if (world.Map[(int)bx, (int)by] != Cell.Floor || world.Blocked(bx, by, 0.3)) continue;
                            if (world.Things.Any(t => t.Kind != ThingKind.Lamp && Math.Abs(t.X - bx) + Math.Abs(t.Y - by) < 1.8)) continue;
                            if (!Raycaster.LineOfSight(world.Map, bx, by, x + 0.5, y + 0.5)) continue;
                            world.Place(x + 0.5, y + 0.5, Math.Atan2(dy, dx));
                            if (!world.Push(push)) continue;
                            g.Run((int)(60 * 0.6 / World.PushSpeed));
                            world.Place(bx, by, Math.Atan2(push.Y + 0.5 - by, push.X + 0.5 - bx));
                            Shot(w, c, "secret");
                            return;
                        }
                }
            }
        }
        Assert.Fail("no push wall to show");
    }

    [AvaloniaFact]
    public void The_Baron()
    {
        var (w, c, g) = Open(7);
        g.Go(Castle.FloorCount - 1, 1);
        var world = g.World;
        world.Invulnerable = true;
        var baron = world.Enemies.First(e => e.Kind == EnemyKind.Baron);
        foreach (var e in world.Enemies.Where(e => e != baron && e.Y < 17)) e.State = EnemyState.Dead;
        world.Place(13.5, 14.8, -Math.PI / 2);
        world.Player.Has[3] = true;
        world.Player.Weapon = Weapon.RotaryGun;
        world.Player.Ammo = 80;
        for (int i = 0; i < 60 * 10 && !(baron.State == EnemyState.Fire && baron.Clock < 0.05 && baron.Shots < 4); i++)
        {
            world.Place(13.5, 14.8, Math.Atan2(baron.Y - 14.8, baron.X - 13.5));
            g.Tick();
        }
        world.Player.Health = 34;
        world.Player.Hurt = 0.4;
        world.Player.HitFrom = 0;
        Shot(w, c, "baron");
    }

    [AvaloniaFact]
    public void The_tally()
    {
        var (w, c, g) = Open(8);
        g.Go(0, 1);
        var world = g.World;
        int n = 0;
        foreach (var e in world.Enemies) if (n++ % 4 != 0) e.State = EnemyState.Dead;
        typeof(World).GetProperty("Kills")!.SetValue(world, world.EnemyTotal * 3 / 4);
        typeof(World).GetProperty("TreasureFound")!.SetValue(world, world.TreasureTotal);
        typeof(World).GetProperty("SecretsFound")!.SetValue(world, world.SecretTotal);
        world.Score = 6100;
        g.Run(60 * 70);
        typeof(World).GetProperty("Finished")!.SetValue(world, true);
        g.Run(60 * 4);
        Shot(w, c, "tally");
    }

    [AvaloniaFact]
    public void The_high_scores()
    {
        var (w, c, g) = Open(9);
        g.Go(4);
        for (int i = 0; i < 10 && g.State == GameState.Playing; i++)
        {
            g.World.Score = 47300;
            g.World.Player.Health = 0;
            g.Run((int)(60 * GameEngine.DyingSeconds) + 10);
            g.Run(60 * 3);
        }
        g.Run(60 * 7);
        g.Initials!.Type('A');
        g.Initials.Type('V');
        g.Initials.Type('A');
        g.Initials.Finish();
        g.Tick();
        c.Advance(1.5);
        Shot(w, c, "high-scores");
    }
}
