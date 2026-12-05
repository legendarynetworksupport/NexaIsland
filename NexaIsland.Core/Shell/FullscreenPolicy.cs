namespace NexaIsland.Core.Shell;

/// <summary>Platform-independent policy for deciding whether the island should hide behind fullscreen content.</summary>
public static class FullscreenPolicy
{
    public const uint QunsNotPresent = 1;
    public const uint QunsBusy = 2;
    public const uint QunsRunningD3dFullScreen = 3;
    public const uint QunsPresentationMode = 4;
    public const uint QunsAcceptsNotifications = 5;

    public static bool ShouldHide(
        uint notificationState,
        bool foregroundCoversMonitor,
        string? foregroundWindowClass,
        bool isOwnProcess)
    {
        if (isOwnProcess || IsShellWindow(foregroundWindowClass))
            return false;

        if (notificationState is QunsBusy or QunsRunningD3dFullScreen or QunsPresentationMode)
            return true;

        return foregroundCoversMonitor;
    }

    private static bool IsShellWindow(string? windowClass) =>
        string.Equals(windowClass, "Progman", StringComparison.OrdinalIgnoreCase) ||
        string.Equals(windowClass, "WorkerW", StringComparison.OrdinalIgnoreCase) ||
        string.Equals(windowClass, "Shell_TrayWnd", StringComparison.OrdinalIgnoreCase) ||
        string.Equals(windowClass, "Shell_SecondaryTrayWnd", StringComparison.OrdinalIgnoreCase);
}
