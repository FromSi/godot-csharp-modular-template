using Godot;

namespace Game.Game.Common.UI;

/// <summary>
/// The one pulse of the screen's "can be taken now" marks — an upgrade that can be bought, the button that opens
/// them while points wait —: a wave of a second read from the clock, so every mark on the screen pulses together, in
/// one look (<see cref="WhiteLine"/>). A mark redraws every frame while it pulses.
/// </summary>
public static class UIPulse
{
    private const ulong PeriodMsec = 1000;

    // From -1 to 1 and back once a second, the same everywhere at a moment (the phase from the milliseconds within the
    // period: precise however long the game has been running).
    public static float Wave => Mathf.Sin((float)(Time.GetTicksMsec() % PeriodMsec / (double)PeriodMsec) * Mathf.Tau);

    // The white line round a mark: fading between 0.2 and 0.9.
    public static Color WhiteLine => new(Colors.White, 0.55f + 0.35f * Wave);
}
