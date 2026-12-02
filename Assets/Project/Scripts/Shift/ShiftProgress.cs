// Remembers which shift the player chose/reached across scene reloads within one play session
// (a plain static field survives scene loads, it just resets when the game is fully closed and reopened)
public static class ShiftProgress
{
    public const int MaxShift = 3;

    // 1, 2 or 3 - set by the title screen's shift-select buttons, advanced by GameOverPanel's Next Shift button
    public static int CurrentShift = 1;
}
