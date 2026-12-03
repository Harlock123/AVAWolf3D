using Avalonia.Input;

namespace AVAWolf3D.Engine;

/// <summary>
/// Keyboard and gamepad boiled down to the controls. Up (or W) walks forward: up means forward.
/// </summary>
public sealed class InputHandler : IDisposable
{
    private readonly List<Key> _held = [];
    private readonly ControllerManager _pad = new(0);

    public void OnKeyDown(Key key)
    {
        _held.Remove(key);
        _held.Add(key);
    }

    public void OnKeyUp(Key key) => _held.Remove(key);
    public bool Has(Key key) => _held.Contains(key);
    private bool Any(params Key[] keys) => keys.Any(_held.Contains);

    public void Update() => _pad.Update();

    /// <summary>
    /// Up and down (or W and S) walk; left and right turn; A and D step sideways. Ctrl or F fires, Space or E uses
    /// (doors, the lift), Shift runs, 1 to 4 pick a weapon and Q or Tab change it. On a gamepad: the left stick walks
    /// and steps, the right stick (or the D-pad) turns, the right trigger or X fires, A uses, the left trigger runs and
    /// the shoulder buttons change weapon.
    /// </summary>
    public Controls Player
    {
        get
        {
            var p = _pad;
            int move = (Any(Key.Up, Key.W) || p.DPadUp || p.LeftStickY < -0.4f ? 1 : 0) - (Any(Key.Down, Key.S) || p.DPadDown || p.LeftStickY > 0.4f ? 1 : 0);
            int turn = (Any(Key.Right) || p.DPadRight || p.RightStickX > 0.35f ? 1 : 0) - (Any(Key.Left) || p.DPadLeft || p.RightStickX < -0.35f ? 1 : 0);
            int strafe = (Any(Key.D) || p.LeftStickX > 0.4f ? 1 : 0) - (Any(Key.A) || p.LeftStickX < -0.4f ? 1 : 0);
            bool fire = Any(Key.LeftCtrl, Key.RightCtrl, Key.F) || p.ButtonX || p.RightTrigger > 0.4f;
            bool use = Any(Key.Space, Key.E) || p.ButtonA;
            bool run = Any(Key.LeftShift, Key.RightShift) || p.LeftTrigger > 0.4f;
            int weapon = Any(Key.Tab) || p.RightBumper ? 1 : Any(Key.Q) || p.LeftBumper ? -1 : 0;
            int select = Any(Key.D1) ? 1 : Any(Key.D2) ? 2 : Any(Key.D3) ? 3 : Any(Key.D4) ? 4 : 0;
            return new Controls(move, turn, strafe, fire, use, weapon, run, select);
        }
    }

    /// <summary>Enter.</summary>
    public bool Start => Any(Key.Enter) || _pad.ButtonStart;

    public bool PadUp => _pad.DPadUp || _pad.LeftStickY < -0.5f;
    public bool PadDown => _pad.DPadDown || _pad.LeftStickY > 0.5f;
    public bool PadLeft => _pad.DPadLeft || _pad.LeftStickX < -0.5f;
    public bool PadRight => _pad.DPadRight || _pad.LeftStickX > 0.5f;
    public bool PadAccept => _pad.ButtonA || _pad.ButtonB;
    public bool PadDone => _pad.ButtonStart;
    public bool PadPause => _pad.ButtonStart;
    public bool PadBack => _pad.ButtonBack;

    public void Dispose() => _pad.Dispose();
}
