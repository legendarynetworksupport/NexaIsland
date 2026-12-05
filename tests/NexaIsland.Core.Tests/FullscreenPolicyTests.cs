using NexaIsland.Core.Shell;
using Xunit;

namespace NexaIsland.Core.Tests;

public sealed class FullscreenPolicyTests
{
    [Fact]
    public void WindowsNotificationStateConstantsMatchTheWin32Contract()
    {
        Assert.Equal(2u, FullscreenPolicy.QunsBusy);
        Assert.Equal(3u, FullscreenPolicy.QunsRunningD3dFullScreen);
        Assert.Equal(4u, FullscreenPolicy.QunsPresentationMode);
        Assert.Equal(5u, FullscreenPolicy.QunsAcceptsNotifications);
    }

    [Theory]
    [InlineData(FullscreenPolicy.QunsBusy)]
    [InlineData(FullscreenPolicy.QunsRunningD3dFullScreen)]
    [InlineData(FullscreenPolicy.QunsPresentationMode)]
    public void HidesWhenWindowsReportsFullscreenState(uint state) =>
        Assert.True(FullscreenPolicy.ShouldHide(state, false, "GameWindow", false));

    [Fact]
    public void DoesNotTreatAcceptsNotificationsAsFullscreen() =>
        Assert.False(FullscreenPolicy.ShouldHide(FullscreenPolicy.QunsAcceptsNotifications, false, "GameWindow", false));

    [Fact]
    public void UsesMonitorCoverageAsFallback() =>
        Assert.True(FullscreenPolicy.ShouldHide(0, true, "GameWindow", false));

    [Theory]
    [InlineData("Progman")]
    [InlineData("WorkerW")]
    [InlineData("Shell_TrayWnd")]
    [InlineData("Shell_SecondaryTrayWnd")]
    public void DoesNotHideForDesktopAndTaskbar(string windowClass) =>
        Assert.False(FullscreenPolicy.ShouldHide(FullscreenPolicy.QunsBusy, true, windowClass, false));

    [Fact]
    public void DoesNotHideForOwnProcess() =>
        Assert.False(FullscreenPolicy.ShouldHide(FullscreenPolicy.QunsBusy, true, "NexaIsland", true));
}
