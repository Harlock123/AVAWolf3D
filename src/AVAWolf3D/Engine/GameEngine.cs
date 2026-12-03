namespace AVAWolf3D.Engine;

public enum GameState { Title, ChooseSkill, Attract, Playing, Paused, GameOver, EnterInitials, HighScores }

public enum Phase
{
    /// <summary>The floor's name card.</summary>
    Intro,
    Play,
    /// <summary>The player down: the screen reddens before the floor starts again.</summary>
    Dying,
    /// <summary>The lift: guards, secrets, treasure and time counted up into bonus points.</summary>
    Tally,
}

/// <summary>
/// The whole game with no UI: the title, the difficulty, the floors in order, lives, scoring and the tally at each
/// lift, the high-score table and the demonstration. <see cref="Update"/> runs in fixed 60 Hz steps, so it plays the
/// same at any frame rate.
/// </summary>
public sealed class GameEngine
{
    public const double TitleIdleSeconds = 16, HighScoreSeconds = 10, IntroSeconds = 2.2, DyingSeconds = 2.4;
    public const double TallySeconds = 7, OverSeconds = 6, AttractSeconds = 50;
    public const int StartLives = 3, PerfectBonus = 5000, ParBonusPerSecond = 25, LifeEvery = 40000;

    public static readonly string[] SkillNames = ["RECRUIT", "AGENT", "COMMANDO", "IRON NERVE"];
    public static readonly string[] SkillNotes =
    [
        "FEWER GUARDS, AND THEY SHOOT WIDE",
        "THE CASTLE AS ITS GARRISON KEEPS IT",
        "MORE GUARDS, QUICKER ON THE TRIGGER",
        "THE WHOLE GARRISON, AND NO MERCY",
    ];

    private double _accumulator, _idle;
    private bool _startPrev, _firePrev, _tunePending = true;
    private int _movePrev;
    private readonly Random _random;
    private Autopilot? _pilot;
    private int _floorStartScore, _nextLife = LifeEvery, _livesCounted;
    private (int Health, int Ammo, bool[] Has, Weapon Weapon)? _carry;

    public GameEngine(HighScoreTable? table = null, int? seed = null)
    {
        HighScores = table ?? HighScoreTable.Load();
        _random = seed is { } s ? new Random(s) : new Random();
        World = new World(Castle.Floor(0), _random);
    }

    public event Action<Sfx>? Sound;

    public GameState State { get; private set; } = GameState.Title;
    public Phase Phase { get; private set; } = Phase.Intro;
    public double StateTime { get; private set; }
    public double PhaseTime { get; private set; }
    public HighScoreTable HighScores { get; }
    public InitialsEntry? Initials { get; private set; }
    public int NewEntryIndex { get; private set; } = -1;
    public bool Silent { get; set; }
    public World World { get; private set; }
    /// <summary>The floor being played, from 0.</summary>
    public int Floor { get; private set; }
    /// <summary>The difficulty, 0 to 3.</summary>
    public int Skill { get; set; } = 1;
    public int Lives { get; private set; }
    public int Score => World.Score;
    /// <summary>The bonuses earned at the lift: every guard, every secret, every treasure, and time under par.</summary>
    public (int Kills, int Secrets, int Treasure, int Time) Bonus { get; private set; }
    public bool Won { get; private set; }

    public static int Percent(int found, int total) => total == 0 ? 100 : found * 100 / total;

    private void Play(Sfx s)
    {
        if (!Silent) Sound?.Invoke(s);
    }

    public void Update(double dt, Controls c, bool start)
    {
        _accumulator += Math.Min(dt, 0.25);
        while (_accumulator >= World.Step)
        {
            _accumulator -= World.Step;
            Tick(c, start);
        }
    }

    public void Tick(Controls c = default, bool start = false)
    {
        StateTime += World.Step;
        bool startPressed = start && !_startPrev;
        _startPrev = start;
        bool fire = c.Fire && !_firePrev;
        _firePrev = c.Fire;
        int move = c.Move != _movePrev ? c.Move : 0;
        _movePrev = c.Move;
        switch (State)
        {
            case GameState.Title:
                if (_tunePending) { _tunePending = false; Play(Sfx.TitleTune); }
                _idle += World.Step;
                if (startPressed || fire) ChooseSkill();
                else if (_idle > TitleIdleSeconds) StartAttract();
                break;
            case GameState.ChooseSkill:
                // Up is forward on the controls: up the list.
                if (move != 0)
                {
                    Skill = Math.Clamp(Skill - move, 0, SkillNames.Length - 1);
                    Play(Sfx.Select);
                }
                if ((startPressed || fire) && StateTime > 0.2) StartGame();
                break;
            case GameState.Attract:
                Simulate(_pilot!.Next(World), false);
                if (startPressed) ChooseSkill();
                else if (State == GameState.Attract && StateTime > AttractSeconds) ShowHighScores(-1);
                break;
            case GameState.Playing:
                Simulate(c, startPressed);
                break;
            case GameState.GameOver:
                if (StateTime > OverSeconds || (startPressed || fire) && StateTime > 1.5)
                {
                    if (HighScores.Qualifies(Score))
                    {
                        State = GameState.EnterInitials;
                        StateTime = 0;
                        Initials = new InitialsEntry(HighScores.LastInitials);
                    }
                    else ShowHighScores(-1);
                }
                break;
            case GameState.EnterInitials:
                if (Initials is { IsDone: true } done)
                {
                    int place = HighScores.Insert(done.Initials, Score, Floor + 1);
                    HighScores.Save();
                    ShowHighScores(place);
                }
                break;
            case GameState.HighScores:
                if (startPressed || fire) ChooseSkill();
                else if (StateTime > HighScoreSeconds) ReturnToTitle();
                break;
        }
    }

    public void ChooseSkill()
    {
        State = GameState.ChooseSkill;
        StateTime = 0;
        Play(Sfx.Select);
    }

    public void StartGame()
    {
        State = GameState.Playing;
        StateTime = 0;
        Lives = StartLives;
        Won = false;
        NewEntryIndex = -1;
        _pilot = null;
        _carry = null;
        _nextLife = LifeEvery;
        _floorStartScore = 0;
        BeginFloor(0);
        Play(Sfx.MusicStop);
    }

    private void StartAttract()
    {
        State = GameState.Attract;
        StateTime = 0;
        _pilot = new Autopilot();
        _carry = null;
        _floorStartScore = 0;
        Skill = 1;
        BeginFloor(0);
        World.Invulnerable = true;
        SetPhase(Phase.Play);
    }

    private void BeginFloor(int index)
    {
        Floor = index;
        World = new World(Castle.Floor(index), _random, Skill) { Score = _floorStartScore };
        _livesCounted = 0;
        if (_carry is { } k)
        {
            var p = World.Player;
            p.Health = k.Health;
            p.Ammo = k.Ammo;
            Array.Copy(k.Has, p.Has, 4);
            p.Weapon = k.Weapon;
        }
        SetPhase(Phase.Intro);
    }

    private void SetPhase(Phase p)
    {
        Phase = p;
        PhaseTime = 0;
    }

    private void Simulate(Controls c, bool startPressed)
    {
        PhaseTime += World.Step;
        var w = World;
        switch (Phase)
        {
            case Phase.Intro:
                if (PhaseTime > IntroSeconds)
                {
                    SetPhase(Phase.Play);
                    Play(Floor == Castle.FloorCount - 1 ? Sfx.BossTune : Sfx.LevelTune);
                }
                break;
            case Phase.Play:
                w.Tick(c);
                if (w.LivesWon > _livesCounted)
                {
                    Lives += w.LivesWon - _livesCounted;
                    _livesCounted = w.LivesWon;
                }
                if (w.Score >= _nextLife && State == GameState.Playing)
                {
                    _nextLife += LifeEvery;
                    Lives++;
                    w.Say("AN EXTRA LIFE!", 2);
                    Play(Sfx.ExtraLife);
                }
                if (w.Player.Health <= 0) { SetPhase(Phase.Dying); Play(Sfx.MusicStop); }
                else if (w.Finished) EndFloor();
                break;
            case Phase.Dying:
                w.Tick(default);
                if (PhaseTime > DyingSeconds) AfterDeath();
                break;
            case Phase.Tally:
                if (PhaseTime > TallySeconds || startPressed && PhaseTime > 1) AfterTally();
                break;
        }

        foreach (var s in w.Heard) Play(s);
        w.Heard.Clear();
    }

    private void EndFloor()
    {
        var w = World;
        int Perfect(int found, int total) => total > 0 && found >= total ? PerfectBonus : 0;
        int time = Math.Max(0, w.Plan.Par - (int)w.Time) * ParBonusPerSecond;
        Bonus = (Perfect(w.Kills, w.EnemyTotal), Perfect(w.SecretsFound, w.SecretTotal), Perfect(w.TreasureFound, w.TreasureTotal), time);
        w.Score += Bonus.Kills + Bonus.Secrets + Bonus.Treasure + Bonus.Time;
        Play(Sfx.MusicStop);
        Play(Sfx.Tally);
        SetPhase(Phase.Tally);
    }

    private void AfterTally()
    {
        if (State == GameState.Attract) { ShowHighScores(-1); return; }
        var p = World.Player;
        _carry = (p.Health, p.Ammo, (bool[])p.Has.Clone(), p.Weapon);
        _floorStartScore = World.Score;
        if (Floor + 1 >= Castle.FloorCount)
        {
            Won = true;
            EndGame();
            Play(Sfx.VictoryTune);
            return;
        }
        BeginFloor(Floor + 1);
    }

    private void AfterDeath()
    {
        if (State == GameState.Attract) { ShowHighScores(-1); return; }
        Lives--;
        if (Lives <= 0)
        {
            EndGame();
            Play(Sfx.GameOverTune);
            return;
        }
        // The floor starts again from the lift, with a knife, a pistol, and the score it began with.
        _carry = null;
        BeginFloor(Floor);
    }

    private void EndGame()
    {
        State = GameState.GameOver;
        StateTime = 0;
    }

    public void ReturnToTitle()
    {
        State = GameState.Title;
        StateTime = 0;
        _idle = 0;
        _tunePending = true;
        Play(Sfx.MusicStop);
    }

    private void ShowHighScores(int place)
    {
        State = GameState.HighScores;
        StateTime = 0;
        NewEntryIndex = place;
        Play(Sfx.MusicStop);
    }

    public void Pause()
    {
        if (State == GameState.Playing) State = GameState.Paused;
    }

    public void Resume()
    {
        if (State == GameState.Paused) State = GameState.Playing;
    }

    // ───────────────────────────── for tests ─────────────────────────────

    public void Run(int steps, Controls c = default)
    {
        for (int i = 0; i < steps; i++) Tick(c);
    }

    /// <summary>Straight into play on this floor (from 0), past the menu and the name card.</summary>
    public void Go(int floor = 0, int skill = 1)
    {
        Skill = skill;
        StartGame();
        BeginFloor(floor);
        SetPhase(Phase.Play);
    }
}
