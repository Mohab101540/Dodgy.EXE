// One place that decides whether the on-screen touch controls (FLIP, pause) are used.
// Only a real Android build shows them. The editor never does, whatever the build target,
// because PC and editor play use the keyboard (Space to flip, Esc to pause).
public static class PlatformControls
{
    public static bool ShowMobileControls
    {
        get
        {
#if UNITY_ANDROID && !UNITY_EDITOR
            return true;
#else
            return false;
#endif
        }
    }
}
