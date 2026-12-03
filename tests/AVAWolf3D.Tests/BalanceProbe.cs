using AVAWolf3D.Engine;

namespace AVAWolf3D.Tests;

/// <summary>
/// Not a test: with WOLF3D_BALANCE set, the demonstration's player plays every floor for real (it can be hurt and
/// killed) at each difficulty and prints how it went. A rough guide to how hard the castle is.
/// </summary>
public sealed class BalanceProbe(ITestOutputHelper output)
{
    [Fact]
    public void Probe()
    {
        if (Environment.GetEnvironmentVariable("WOLF3D_BALANCE") is null) return;
        for (int skill = 0; skill < 4; skill++)
        {
            var line = new List<string>();
            int deaths = 0;
            for (int f = 0; f < Castle.FloorCount; f++)
            {
                int tries = 0;
                World w;
                do
                {
                    w = new World(Castle.Floor(f), new Random(f * 31 + tries), skill);
                    var pilot = new Autopilot();
                    w.Player.Has[2] = f > 0;
                    w.Player.Ammo = 40;
                    for (int i = 0; i < 60 * 60 * 8 && !w.Finished && w.Player.Health > 0; i++) w.Tick(pilot.Next(w));
                    tries++;
                } while (!w.Finished && tries < 5);
                deaths += tries - 1;
                line.Add($"{f + 1}:{(w.Finished ? "ok" : "X")}{tries - 1}d {w.Player.Health}hp {w.Kills}/{w.EnemyTotal} {(int)w.Time}s");
            }
            output.WriteLine($"{GameEngine.SkillNames[skill],-10} deaths {deaths}: {string.Join("  ", line)}");
        }
    }
}
