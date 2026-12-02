using UnityEngine;

// Player-adjustable settings that persist between play sessions (PlayerPrefs backed)
public static class GameSettings
{
    private const string MusicKey = "Settings_MusicVolume";
    private const string SfxKey = "Settings_SfxVolume";
    private const string CameraMotionKey = "Settings_CameraMotion";

    public static float MusicVolume
    {
        get { return PlayerPrefs.GetFloat(MusicKey, 1f); }
        set { PlayerPrefs.SetFloat(MusicKey, value); }
    }

    public static float SfxVolume
    {
        get { return PlayerPrefs.GetFloat(SfxKey, 1f); }
        set { PlayerPrefs.SetFloat(SfxKey, value); }
    }

    // Off reduces camera "juice" for motion-sensitive players: no look-ahead shift while walking/sprinting
    public static bool CameraMotionEnabled
    {
        get { return PlayerPrefs.GetInt(CameraMotionKey, 1) == 1; }
        set { PlayerPrefs.SetInt(CameraMotionKey, value ? 1 : 0); }
    }
}
