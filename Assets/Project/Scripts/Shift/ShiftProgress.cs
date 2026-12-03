using UnityEngine;

// Remembers which shift the player chose/reached across scene reloads within one play session
// (a plain static field survives scene loads, it just resets when the game is fully closed and reopened)
// The furthest shift reached is the one thing saved for good (in PlayerPrefs), so Continue works after closing the game
public static class ShiftProgress
{
    public const int MaxShift = 3;

    // 1, 2 or 3 - set by the title screen's shift-select buttons, advanced by GameOverPanel's Next Shift button
    public static int CurrentShift = 1;

    // How many seconds of extra patience every customer gets when the shift before earned a B or better
    public const float BonusPatienceSeconds = 15f;

    // Each shift's grade score this run (0 to 1, the same score the report card stamps), -1 means not played yet
    public static float[] ShiftScores = { -1f, -1f, -1f };
    // Extra patience every customer gets this shift (0, or BonusPatienceSeconds after an A or B on the shift before)
    public static float BonusPatience = 0f;

    // The key the furthest shift reached is saved under (saved between play sessions, like the Settings)
    private const string HighestShiftKey = "Progress_HighestShift";

    /* Public HighestShiftReached Property:
     * ~ The furthest shift the player has reached, saved between play sessions so Continue and the shift select remember it
     * ~ Starts at 1, since Shift 1 is always open
     */
    public static int HighestShiftReached
    {
        get { return PlayerPrefs.GetInt(HighestShiftKey, 1); }
    }

    /* Public UnlockShift Method:
     * ~ Called when Next Shift moves on, saves the new shift as reached if it's further than before
     */
    public static void UnlockShift(int shiftNumber)
    {
        // Further than before: saves it
        if (shiftNumber > HighestShiftReached)
        {
            PlayerPrefs.SetInt(HighestShiftKey, shiftNumber);
            PlayerPrefs.Save();
        }
    }

    /* Public ResetProgress Method:
     * ~ Called by New Game, wipes the saved furthest shift back to Shift 1
     * ~ So Continue hides again and Shift 2 and 3 lock again until they're reached in the new game
     */
    public static void ResetProgress()
    {
        PlayerPrefs.DeleteKey(HighestShiftKey);
        PlayerPrefs.Save();
    }

    /* Public ResetRun Method:
     * ~ Called when a shift is picked on the title screen, so every run starts with a clean report card history
     * ~ Clears every shift's score and any bonus patience
     */
    public static void ResetRun()
    {
        for (int i = 0; i < ShiftScores.Length; i++)
        {
            ShiftScores[i] = -1f;
        }

        BonusPatience = 0f;
    }

    /* Public RecordScore Method:
     * ~ Called by GameOverPanel when a shift ends, saves that shift's grade score
     * ~ A Restart replaces the score, so the history always has each shift's latest try
     */
    public static void RecordScore(float gradeScore)
    {
        ShiftScores[CurrentShift - 1] = gradeScore;
    }

    /* Public EarnsBonus Method:
     * ~ True when a grade score is a B or better, which earns the next shift BonusPatienceSeconds of extra patience
     */
    public static bool EarnsBonus(float gradeScore)
    {
        string letter = ShiftGrading.GetLetterGrade(gradeScore);

        // S, A and B earn the bonus
        if (letter == "S" || letter == "A" || letter == "B")
        {
            return true;
        }
        // C and below don't
        else
        {
            return false;
        }
    }

    /* Public OverallScore Method:
     * ~ The average of every shift played this run, used for the Overall grade on the last report card
     * ~ Returns -1 when no shift has been played yet
     */
    public static float OverallScore()
    {
        float total = 0f;
        int played = 0;

        for (int i = 0; i < ShiftScores.Length; i++)
        {
            // Only counts shifts that have a score
            if (ShiftScores[i] >= 0f)
            {
                total += ShiftScores[i];
                played++;
            }
        }

        // Nothing played yet
        if (played == 0)
        {
            return -1f;
        }
        else
        {
            return total / played;
        }
    }
}
