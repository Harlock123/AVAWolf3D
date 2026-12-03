using Avalonia.Input;
using AVAWolf3D.Engine;
using AVAWolf3D.Render;

namespace AVAWolf3D.Tests;

public sealed class GameplayTests
{
    private static GameEngine NewEngine(int seed = 3) =>
        new(HighScoreTable.Load(Path.Combine(Path.GetTempPath(), "avawolf3d-test-" + Guid.NewGuid().ToString("N"))), seed) { Silent = true };

    /// <summary>
    /// A small floor for the rules: room A (the start) with a door east to room B, a push wall south into a
    /// secret closet C, a gold door from B south into room E, and the lift in E's south wall.
    /// </summary>
    private static readonly string[] TestRows =
    [
        "############",
        "#@....#....#",
        "#.....D....#",
        "#.....#....#",
        "#.....#....#",
        "##P#######G#",
        "#..#.......#",
        "#..#.......#",
        "#..#.......#",
        "#######L####",
    ];

    private static World Test(IReadOnlyList<Item>? items = null, IReadOnlyList<Post>? posts = null, int seed = 1, int skill = 1) =>
        new(new LevelPlan("TEST", Look.Stone, 0, TestRows, items ?? [], posts ?? [], 60), new Random(seed), skill);

    private static void Run(World w, int frames, Controls c = default)
    {
        for (int i = 0; i < frames; i++) w.Tick(c);
    }

    private const double East = 0, South = Math.PI / 2, West = Math.PI, North = -Math.PI / 2;

    // ───────────────────────────── the castle ─────────────────────────────

    [Fact]
    public void Every_floor_is_closed_and_well_formed()
    {
        for (int f = 0; f < Castle.FloorCount; f++)
        {
            var plan = Castle.Floor(f);
            Assert.All(plan.Rows, r => Assert.Equal(plan.Width, r.Length));
            for (int x = 0; x < plan.Width; x++)
            {
                Assert.Contains(plan.Rows[0][x], "#BXL");
                Assert.Contains(plan.Rows[^1][x], "#BXL");
            }
            Assert.All(plan.Rows, r => { Assert.Contains(r[0], "#BXL"); Assert.Contains(r[^1], "#BXL"); });
            Assert.Equal(1, plan.Rows.Sum(r => r.Count(ch => ch == '@')));
            Assert.Contains(plan.Rows, r => r.Contains('L'));
            // Every door and push wall has wall on two opposite sides and floor on the other two.
            for (int y = 1; y < plan.Height - 1; y++)
                for (int x = 1; x < plan.Width - 1; x++)
                {
                    if (!"DGSP".Contains(plan.Rows[y][x])) continue;
                    bool Wall(char c) => "#BX".Contains(c);
                    bool wallLR = Wall(plan.Rows[y][x - 1]) && Wall(plan.Rows[y][x + 1]);
                    bool wallUD = Wall(plan.Rows[y - 1][x]) && Wall(plan.Rows[y + 1][x]);
                    Assert.True(wallLR ^ wallUD, $"{plan.Name}: the door at {x},{y} needs walls on exactly two opposite sides");
                }
            // A key for every lock: the gold key lies about (or the Baron carries it).
            if (plan.Rows.Any(r => r.Contains('G')))
                Assert.True(plan.Items.Any(i => i.Kind == ThingKind.GoldKey) || plan.Posts.Any(p => p.Kind == EnemyKind.Baron), plan.Name);
            if (plan.Rows.Any(r => r.Contains('S'))) Assert.Contains(plan.Items, i => i.Kind == ThingKind.SilverKey);
            Assert.True(plan.Posts.Count(p => p.Skill == 0) >= 6, $"{plan.Name}: a garrison");
        }
    }

    [Fact]
    public void The_floors_have_secrets_and_are_the_same_every_time()
    {
        for (int f = 0; f < Castle.FloorCount - 1; f++)
        {
            var a = Castle.Generate(f, 7919 * (f + 3));
            var b = Castle.Generate(f, 7919 * (f + 3));
            Assert.Equal(a.Rows, b.Rows);
            Assert.Equal(a.Posts, b.Posts);
            Assert.Contains(a.Rows, r => r.Contains('P'));
        }
    }

    [Fact]
    public void Every_open_square_of_every_floor_can_be_walked_to()
    {
        for (int f = 0; f < Castle.FloorCount; f++)
        {
            var w = new World(Castle.Floor(f), new Random(1));
            var blocked = w.Things.Where(t => t.Blocks).Select(t => ((int)t.X, (int)t.Y)).ToHashSet();
            bool Open(int x, int y) => w.Map[x, y] is Cell.Floor or Cell.Door or Cell.GoldDoor or Cell.SilverDoor or Cell.Push && !blocked.Contains((x, y));
            var seen = new HashSet<(int, int)> { ((int)w.Player.X, (int)w.Player.Y) };
            var q = new Queue<(int X, int Y)>(seen);
            while (q.Count > 0)
            {
                var (x, y) = q.Dequeue();
                foreach (var n in new[] { (x + 1, y), (x - 1, y), (x, y + 1), (x, y - 1) })
                    if (w.Map.Inside(n.Item1, n.Item2) && Open(n.Item1, n.Item2) && seen.Add(n)) q.Enqueue(n);
            }
            for (int y = 0; y < w.Map.Height; y++)
                for (int x = 0; x < w.Map.Width; x++)
                    if (Open(x, y)) Assert.True(seen.Contains((x, y)), $"{w.Plan.Name}: {x},{y} is cut off");
            // And nothing worth having sits where it can't be reached.
            Assert.All(w.Things.Where(t => !t.Decor), t => Assert.Contains(((int)t.X, (int)t.Y), seen));
        }
    }

    // ───────────────────────────── rays, walls and doors ─────────────────────────────

    [Fact]
    public void Rays_measure_the_distance_to_the_wall()
    {
        var w = Test();
        var east = Raycaster.Cast(w.Map, 1.5, 1.5, 1, 0);
        Assert.Equal(4.5, east.Distance, 6);
        Assert.Equal(Cell.Wall, east.Cell);
        Assert.Equal(0.5, Raycaster.Cast(w.Map, 1.5, 1.5, 0, -1).Distance, 6);
    }

    [Fact]
    public void A_shut_door_stops_a_ray_at_its_middle_and_an_open_one_lets_it_through()
    {
        var w = Test();
        var door = w.Map.DoorAt(6, 2)!;
        Assert.False(door.AcrossX);
        var shut = Raycaster.Cast(w.Map, 4.5, 2.5, 1, 0);
        Assert.Equal(Cell.Door, shut.Cell);
        Assert.Equal(2.0, shut.Distance, 6);
        door.Open = 1;
        Assert.Equal(6.5, Raycaster.Cast(w.Map, 4.5, 2.5, 1, 0).Distance, 6);
        Assert.True(Raycaster.LineOfSight(w.Map, 4.5, 2.5, 9.5, 2.5));
    }

    [Fact]
    public void Walls_stop_the_player_and_they_slide_along_them()
    {
        var w = Test();
        w.Place(4.5, 1.5, East);
        Run(w, 120, new Controls(Move: 1));
        Assert.InRange(w.Player.X, 5.5, 6 - World.PlayerRadius + 1e-9);
        w.Place(4.0, 1.5, Math.PI / 4);
        double y0 = w.Player.Y;
        Run(w, 30, new Controls(Move: 1));
        Assert.True(w.Player.Y > y0 + 0.5);
    }

    [Fact]
    public void Using_a_door_opens_it_and_it_shuts_again_later()
    {
        var w = Test();
        w.Place(5.2, 2.5, East);
        var door = w.Map.DoorAt(6, 2)!;
        Run(w, 1, new Controls(Use: true));
        Run(w, 60);
        Assert.Equal(1, door.Open);
        Run(w, 50, new Controls(Move: 1));
        Assert.True(w.Player.X > 7, "through the doorway");
        Run(w, 60 * 8);
        Assert.Equal(0, door.Open);
    }

    [Fact]
    public void A_gold_door_needs_the_gold_key()
    {
        var w = Test();
        var door = w.Map.DoorAt(10, 5)!;
        Assert.True(door.AcrossX);
        w.Place(10.5, 4.3, South);
        Run(w, 1, new Controls(Use: true));
        Run(w, 60);
        Assert.Equal(0, door.Open);
        Assert.Contains("GOLD", w.Message);
        w.Player.GoldKey = true;
        Run(w, 1);
        Run(w, 1, new Controls(Use: true));
        Run(w, 60);
        Assert.Equal(1, door.Open);
    }

    [Fact]
    public void A_push_wall_slides_back_two_squares_and_counts_as_a_secret()
    {
        var w = Test();
        Assert.Equal(1, w.SecretTotal);
        w.Place(2.5, 4.4, South);
        Assert.Equal(Cell.Push, w.Map[2, 5]);
        // Before it moves it stops a ray like any wall.
        Assert.Equal(0.6, Raycaster.Cast(w.Map, 2.5, 4.4, 0, 1).Distance, 6);
        Run(w, 1, new Controls(Use: true));
        Assert.Equal(1, w.SecretsFound);
        // Half a square along, the ray stops at the block where it is.
        Run(w, (int)(0.5 / World.PushSpeed * 60));
        Assert.InRange(Raycaster.Cast(w.Map, 2.5, 4.4, 0, 1).Distance, 1.0, 1.2);
        Run(w, 60 * 3);
        Assert.Equal(Cell.Floor, w.Map[2, 5]);
        Assert.Equal(Cell.Floor, w.Map[2, 6]);
        Assert.Equal(Cell.Wall, w.Map[2, 7]);
        Assert.Empty(w.Map.Pushes);
        // Pushing it again does nothing: it's an ordinary wall now.
        w.Place(2.5, 6.5, South);
        Run(w, 1, new Controls(Use: true));
        Assert.Equal(1, w.SecretsFound);
        // And the closet is open: walk in.
        w.Place(2.5, 4.5, South);
        Run(w, 40, new Controls(Move: 1));
        Assert.True(w.Player.Y > 6, "into the secret closet");
    }

    [Fact]
    public void A_push_wall_wont_move_into_something_in_the_way()
    {
        var w = Test([new Item(2, 6, ThingKind.Barrel)]);
        w.Place(2.5, 4.4, South);
        Run(w, 1, new Controls(Use: true));
        Run(w, 60);
        Assert.Equal(0, w.SecretsFound);
        Assert.Equal(Cell.Push, w.Map[2, 5]);
    }

    // ───────────────────────────── pickups ─────────────────────────────

    [Fact]
    public void Pickups_do_what_they_say()
    {
        var w = Test([
            new Item(2, 2, ThingKind.FirstAid), new Item(3, 2, ThingKind.Food), new Item(4, 3, ThingKind.Goblet),
            new Item(2, 3, ThingKind.GoldKey), new Item(3, 3, ThingKind.Clip), new Item(4, 1, ThingKind.MachineGun),
        ]);
        var p = w.Player;
        var aid = w.Things.First(t => t.Kind == ThingKind.FirstAid);
        w.Place(2.5, 2.5, East);
        Run(w, 2);
        Assert.False(aid.Taken, "not needed at full health");
        p.Health = 50;
        Run(w, 2);
        Assert.True(aid.Taken);
        Assert.Equal(75, p.Health);
        w.Place(3.5, 2.5, East);
        Run(w, 2);
        Assert.Equal(85, p.Health);

        w.Place(4.5, 3.5, East);
        Run(w, 2);
        Assert.Equal(500, w.Score);
        Assert.Equal(1, w.TreasureFound);

        w.Place(2.5, 3.5, East);
        Run(w, 2);
        Assert.True(p.GoldKey);

        int ammo = p.Ammo;
        w.Place(3.5, 3.5, East);
        Run(w, 2);
        Assert.Equal(ammo + 8, p.Ammo);

        w.Place(4.5, 1.5, East);
        Run(w, 2);
        Assert.True(p.Has[(int)Weapon.MachineGun]);
        Assert.Equal(Weapon.MachineGun, p.Weapon);
        Assert.True(p.Grin > 0, "a grin for a new gun");
    }

    [Fact]
    public void A_medal_is_an_extra_life_and_full_health()
    {
        var g = NewEngine();
        g.Go(0);
        g.World.Things.Add(new Thing { Kind = ThingKind.Medal, X = g.World.Player.X, Y = g.World.Player.Y });
        g.World.Player.Health = 40;
        int lives = g.Lives;
        g.Tick();
        g.Tick();
        Assert.Equal(lives + 1, g.Lives);
        Assert.Equal(100, g.World.Player.Health);
    }

    // ───────────────────────────── the guards ─────────────────────────────

    [Fact]
    public void A_guard_at_his_post_sees_in_front_of_him_but_not_behind_or_through_walls()
    {
        var w = Test(posts: [new Post(8, 3, EnemyKind.Sentry, West)]);
        var s = w.Enemies[0];
        w.Place(7.5, 3.0, East);
        Assert.True(w.Notices(s), "in front of him");
        w.Place(10.5, 3.5, West);
        Assert.True(w.Sees(s));
        Assert.False(w.Notices(s), "behind him");
        w.Place(3.5, 3.5, East);
        Assert.False(w.Sees(s), "through the wall");
    }

    [Fact]
    public void A_sentry_that_sees_you_wakes_and_shoots_you()
    {
        var w = Test(posts: [new Post(9, 3, EnemyKind.Sentry, West)], seed: 7);
        var s = w.Enemies[0];
        w.Place(7.5, 3.5, East);
        Run(w, 60 * 8);
        Assert.NotEqual(EnemyState.Idle, s.State);
        Assert.True(w.Player.Health < 100);
    }

    [Fact]
    public void A_shot_wakes_guards_within_earshot_but_a_shut_door_stops_the_sound()
    {
        var w = Test(posts: [new Post(9, 1, EnemyKind.Sentry, East), new Post(1, 3, EnemyKind.Sentry, West)]);
        Enemy far = w.Enemies[0], near = w.Enemies[1];
        w.Place(4.5, 4.5, East);
        Run(w, 1, new Controls(Fire: true));
        Run(w, 60);
        Assert.NotEqual(EnemyState.Idle, near.State);
        Assert.Equal(EnemyState.Idle, far.State);
        // With the door open, the next shot carries.
        w.Map.DoorAt(6, 2)!.Open = 1;
        w.Map.DoorAt(6, 2)!.Held = -99;
        Run(w, 30);
        Run(w, 1, new Controls(Fire: true));
        Run(w, 60);
        Assert.NotEqual(EnemyState.Idle, far.State);
    }

    [Fact]
    public void The_knife_is_silent()
    {
        var w = Test(posts: [new Post(1, 3, EnemyKind.Sentry, West)]);
        w.Place(4.5, 4.5, East);
        w.Player.Weapon = Weapon.Knife;
        Run(w, 1, new Controls(Fire: true));
        Run(w, 60);
        Assert.Equal(EnemyState.Idle, w.Enemies[0].State);
    }

    [Fact]
    public void A_guard_on_his_beat_walks_and_turns_about()
    {
        var w = Test(posts: [new Post(5, 8, EnemyKind.Sentry, East, Patrol: true)]);
        var s = w.Enemies[0];
        w.Place(1.5, 1.5, North);
        double x0 = s.X;
        Run(w, 60 * 3);
        Assert.True(s.X > x0 + 1.5, "along his beat");
        Run(w, 60 * 6);
        Assert.True(Math.Cos(s.Facing) < 0, "turned about at the wall");
        Assert.Equal(EnemyState.Idle, s.State);
    }

    [Fact]
    public void The_pistol_drops_a_sentry_who_leaves_his_clip()
    {
        var w = Test(posts: [new Post(9, 3, EnemyKind.Sentry, East)], seed: 2);
        var s = w.Enemies[0];
        w.Place(7.5, 3.5, East);
        int ammo = w.Player.Ammo;
        for (int i = 0; i < 20 && s.Alive; i++)
        {
            Run(w, 1, new Controls(Fire: true));
            Run(w, 30);
        }
        Assert.False(s.Alive);
        Assert.True(w.Player.Ammo < ammo);
        Assert.Equal(1, w.Kills);
        Assert.Equal(s.Points, w.Score);
        var clip = Assert.Single(w.Things, t => t.Kind == ThingKind.Clip);
        Assert.True(clip.Dropped);
        ammo = w.Player.Ammo;
        w.Place(clip.X, clip.Y, East);
        Run(w, 2);
        Assert.Equal(ammo + 4, w.Player.Ammo);
    }

    [Fact]
    public void An_iron_guard_leaves_his_machine_gun()
    {
        var w = Test(posts: [new Post(9, 3, EnemyKind.IronGuard, East)], seed: 4);
        var g = w.Enemies[0];
        w.Place(7.5, 3.5, East);
        w.Invulnerable = true;
        w.Player.Ammo = 60;
        for (int i = 0; i < 60 && g.Alive; i++)
        {
            Run(w, 1, new Controls(Fire: true));
            Run(w, 25);
        }
        Assert.False(g.Alive);
        Assert.Contains(w.Things, t => t.Kind == ThingKind.MachineGun);
    }

    [Fact]
    public void A_hound_runs_you_down_and_bites()
    {
        var w = Test(posts: [new Post(10, 1, EnemyKind.Hound, West)], seed: 5);
        w.Place(7.5, 1.5, East);
        Run(w, 60 * 4);
        Assert.True(w.Player.Health < 100);
        Assert.True(Math.Abs(w.Enemies[0].X - w.Player.X) < 1.5);
    }

    [Fact]
    public void Harder_difficulties_bring_more_guards()
    {
        var plan = Castle.Floor(2);
        var counts = Enumerable.Range(0, 4).Select(s => new World(plan, new Random(1), s).EnemyTotal).ToList();
        Assert.True(counts[0] < counts[3], string.Join(",", counts));
        Assert.Equal(counts.OrderBy(c => c), counts);
    }

    [Fact]
    public void The_Baron_drops_the_gold_key()
    {
        var w = new World(Castle.Floor(Castle.FloorCount - 1), new Random(3)) { Invulnerable = true };
        var baron = Assert.Single(w.Enemies, e => e.Kind == EnemyKind.Baron);
        Assert.DoesNotContain(w.Things, t => t.Kind == ThingKind.GoldKey);
        // From the middle of the hall, turning to face him each time.
        w.Player.Ammo = 99;
        for (int i = 0; i < 600 && baron.Alive; i++)
        {
            w.Place(13.5, 14.5, Math.Atan2(baron.Y - 14.5, baron.X - 13.5));
            Run(w, 1, new Controls(Fire: true));
            Run(w, 22);
            w.Player.Ammo = 99;
        }
        Assert.False(baron.Alive);
        Assert.Contains(w.Things, t => t.Kind == ThingKind.GoldKey);
    }

    // ───────────────────────────── the game ─────────────────────────────

    [Fact]
    public void Choosing_a_difficulty_then_starting()
    {
        var g = NewEngine();
        g.Tick(start: true);
        Assert.Equal(GameState.ChooseSkill, g.State);
        g.Run(20);
        Assert.Equal(1, g.Skill);
        g.Tick(new Controls(Move: -1));
        g.Tick();
        g.Tick(new Controls(Move: -1));
        g.Tick();
        Assert.Equal(3, g.Skill);
        g.Tick(new Controls(Move: -1));
        Assert.Equal(3, g.Skill);
        g.Tick();
        g.Tick(new Controls(Move: 1));
        Assert.Equal(2, g.Skill);
        g.Tick(start: true);
        Assert.Equal(GameState.Playing, g.State);
        Assert.Equal(2, g.World.Skill);
    }

    [Fact]
    public void Pulling_the_lever_finishes_the_floor_with_a_tally_and_the_next_one_begins()
    {
        var g = NewEngine();
        g.Go(0);
        var w = g.World;
        int lx = -1, ly = -1;
        for (int y = 0; y < w.Map.Height; y++)
            for (int x = 0; x < w.Map.Width; x++)
                if (w.Map[x, y] == Cell.Lift) (lx, ly) = (x, y);
        var (fx, fy) = new[] { (lx + 1, ly), (lx - 1, ly), (lx, ly + 1), (lx, ly - 1) }.First(c => w.Map[c.Item1, c.Item2] == Cell.Floor);
        w.Place(fx + 0.5, fy + 0.5, Math.Atan2(ly - fy, lx - fx));
        g.Tick(new Controls(Use: true));
        Assert.True(w.Finished);
        g.Tick();
        Assert.Equal(Phase.Tally, g.Phase);
        Assert.True(g.Bonus.Time > 0, "fast enough for a time bonus");
        Assert.Equal(0, g.Bonus.Kills);
        g.Run((int)(60 * GameEngine.TallySeconds) + 5);
        Assert.Equal(1, g.Floor);
        Assert.Equal(Phase.Intro, g.Phase);
        g.Run(60 * 3);
        Assert.Equal(Phase.Play, g.Phase);
    }

    [Fact]
    public void A_perfect_floor_earns_every_bonus()
    {
        var g = NewEngine();
        g.Go(0);
        var w = g.World;
        foreach (var e in w.Enemies) e.State = EnemyState.Dead;
        typeof(World).GetProperty("Kills")!.SetValue(w, w.EnemyTotal);
        typeof(World).GetProperty("TreasureFound")!.SetValue(w, w.TreasureTotal);
        typeof(World).GetProperty("SecretsFound")!.SetValue(w, w.SecretTotal);
        typeof(World).GetProperty("Finished")!.SetValue(w, true);
        g.Tick();
        Assert.Equal(Phase.Tally, g.Phase);
        Assert.Equal(GameEngine.PerfectBonus, g.Bonus.Kills);
        Assert.Equal(GameEngine.PerfectBonus, g.Bonus.Secrets);
        Assert.Equal(GameEngine.PerfectBonus, g.Bonus.Treasure);
    }

    [Fact]
    public void Dying_costs_a_life_and_restarts_the_floor_with_a_pistol_and_the_last_one_ends_the_game()
    {
        var g = NewEngine();
        g.Go(1);
        var p = g.World.Player;
        p.Has[2] = true;
        p.Weapon = Weapon.MachineGun;
        p.Ammo = 70;
        for (int life = GameEngine.StartLives; life > 0; life--)
        {
            g.World.Player.Health = 0;
            g.Tick();
            Assert.Equal(Phase.Dying, g.Phase);
            g.Run((int)(60 * GameEngine.DyingSeconds) + 5);
            if (life > 1)
            {
                Assert.Equal(life - 1, g.Lives);
                Assert.Equal(1, g.Floor);
                Assert.Equal(100, g.World.Player.Health);
                Assert.Equal(Player.StartAmmo, g.World.Player.Ammo);
                Assert.Equal(Weapon.Pistol, g.World.Player.Weapon);
                Assert.False(g.World.Player.Has[2]);
                g.Run(60 * 3);
            }
        }
        Assert.Equal(GameState.GameOver, g.State);
    }

    [Fact]
    public void A_good_score_asks_for_initials_and_goes_in_the_table()
    {
        var g = NewEngine();
        g.Go(0);
        // Past 40,000 the score has earned an extra life, so it takes one more death.
        g.World.Score = 52000;
        for (int i = 0; i < 10 && g.State == GameState.Playing; i++)
        {
            g.World.Player.Health = 0;
            g.Run((int)(60 * GameEngine.DyingSeconds) + 10);
            if (g.State == GameState.Playing) g.World.Score = 52000;
            g.Run(60 * 3);
        }
        Assert.Equal(GameState.GameOver, g.State);
        g.Run(60 * 7);
        Assert.Equal(GameState.EnterInitials, g.State);
        g.Initials!.Type('Z');
        g.Initials.Finish();
        g.Tick();
        Assert.Equal(GameState.HighScores, g.State);
        // Third, behind the 60,000 and 55,000 a fresh table starts with.
        Assert.Equal(2, g.NewEntryIndex);
        Assert.Equal(52000, g.HighScores.Entries[2].Score);
        Assert.StartsWith("Z", g.HighScores.Entries[2].Initials);
    }

    [Fact]
    public void The_keys_walk_turn_step_fire_and_use_the_right_way()
    {
        using var input = new InputHandler();
        var w = Test();
        w.Place(2.5, 2.5, East);
        input.OnKeyDown(Key.W);
        Assert.Equal(1, input.Player.Move);
        Run(w, 20, input.Player);
        input.OnKeyUp(Key.W);
        Assert.True(w.Player.X > 3, "up means forward");

        input.OnKeyDown(Key.Right);
        Run(w, 20, input.Player);
        input.OnKeyUp(Key.Right);
        Assert.True(w.Player.Angle > 0.3, "right turns to the right (toward +y, down the map)");

        w.Place(2.5, 2.5, East);
        input.OnKeyDown(Key.D);
        Run(w, 20, input.Player);
        input.OnKeyUp(Key.D);
        Assert.True(w.Player.Y > 2.8, "D steps to the right");

        int ammo = w.Player.Ammo;
        input.OnKeyDown(Key.LeftCtrl);
        Run(w, 1, input.Player);
        input.OnKeyUp(Key.LeftCtrl);
        Assert.Equal(ammo - 1, w.Player.Ammo);

        w.Place(5.2, 2.5, East);
        input.OnKeyDown(Key.Space);
        Run(w, 1, input.Player);
        input.OnKeyUp(Key.Space);
        Run(w, 60, input.Player);
        Assert.Equal(1, w.Map.DoorAt(6, 2)!.Open);

        input.OnKeyDown(Key.D1);
        Run(w, 1, input.Player);
        input.OnKeyUp(Key.D1);
        Assert.Equal(Weapon.Knife, w.Player.Weapon);
    }

    [Theory]
    [InlineData(0)]
    [InlineData(1)]
    [InlineData(2)]
    [InlineData(3)]
    [InlineData(4)]
    [InlineData(5)]
    [InlineData(6)]
    [InlineData(7)]
    [InlineData(8)]
    public void Every_floor_can_be_finished(int floor)
    {
        // The demonstration's player, unhurt, plays the floor at the hardest difficulty from the start to the lift.
        var w = new World(Castle.Floor(floor), new Random(floor + 1), 3) { Invulnerable = true };
        var pilot = new Autopilot();
        for (int i = 0; i < 60 * 60 * 8 && !w.Finished; i++)
        {
            w.Tick(pilot.Next(w));
            if (w.Player.Ammo < 20) w.Player.Ammo = 50;
        }
        Assert.True(w.Finished, $"{w.Plan.Name}: stuck at {w.Player.X:0.0},{w.Player.Y:0.0} after {w.Time:0}s");
    }

    [Fact]
    public void The_renderer_draws_walls_at_their_distance_and_hides_sprites_behind_them()
    {
        var w = Test(posts: [new Post(9, 3, EnemyKind.Sentry, West)]);
        var r = new Renderer();
        w.Place(1.5, 1.5, East);
        r.Draw(w);
        Assert.Equal(4.5, r.Depth[Renderer.Width / 2], 2);
        Assert.NotEqual(r.At(Renderer.Width / 2, Renderer.Height / 2), r.At(Renderer.Width / 2, 4));

        // The sentry behind the shut door isn't drawn.
        w.Place(3.5, 3.0, East);
        r.Draw(w);
        var hidden = (int[])r.Pixels.Clone();
        w.Enemies[0].X = 99;
        r.Draw(w);
        Assert.Equal(hidden, r.Pixels);
    }

    [Fact]
    public void A_guard_is_drawn_from_the_way_he_faces()
    {
        var e = new Enemy { Kind = EnemyKind.Sentry, X = 5, Y = 5, Facing = 0 };
        // Viewer to the east, looking west (right is north).
        Assert.Equal((Art.Stand, false), Art.FrameOf(e, 8, 5, 0, -1));
        Assert.Equal(Art.BackStand, Art.FrameOf(e, 2, 5, 0, 1).Frame);
        // From the south, looking north (right is east): he faces right.
        Assert.Equal((Art.SideStand, false), Art.FrameOf(e, 5, 8, 1, 0));
        // From the north, looking south (right is west): flipped.
        Assert.Equal((Art.SideStand, true), Art.FrameOf(e, 5, 2, -1, 0));
    }

    [Fact]
    public void The_demonstration_runs_and_hands_over_to_the_high_scores()
    {
        var g = NewEngine();
        g.Run((int)(60 * GameEngine.TitleIdleSeconds) + 5);
        Assert.Equal(GameState.Attract, g.State);
        double x = g.World.Player.X, y = g.World.Player.Y;
        g.Run(60 * 5);
        Assert.True(Math.Abs(g.World.Player.X - x) + Math.Abs(g.World.Player.Y - y) > 1, "the demonstration moves");
        for (int i = 0; i < 60 * 60 && g.State == GameState.Attract; i++) g.Tick();
        Assert.Equal(GameState.HighScores, g.State);
    }
}
