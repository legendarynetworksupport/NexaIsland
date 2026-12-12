using NexaIsland.Core.Security;
using Xunit;

namespace NexaIsland.Core.Tests;

public sealed class FileExecutionPolicyTests
{
    [Theory]
    [InlineData(@"C:\Tools\installer.exe", true)]
    [InlineData(@"C:\Tools\RUN.PS1", true)]
    [InlineData(@"C:\Tools\script.py", true)]
    [InlineData(@"C:\Tools\script.pyw", true)]
    [InlineData(@"C:\Tools\run.sh", true)]
    [InlineData(@"C:\Tools\macro.xlsm", true)]
    [InlineData(@"C:\Tools\addon.xll", true)]
    [InlineData(@"C:\Documents\report.xlsx", false)]
    [InlineData(@"C:\Tools\unsafe.exe. ", true)]
    [InlineData(@"C:\Tools\unsafe.exe   ", true)]
    [InlineData(@"C:\Tools\unsafe.exe:payload.txt", true)]
    [InlineData(@"C:\Tools\unsafe.exe::$DATA", true)]
    [InlineData(@"C:unsafe.exe", true)]
    [InlineData(@"\server\share\run.cmd", true)]
    [InlineData(@"C:\Tools\shortcut.url", true)]
    [InlineData(@"C:\Tools\registration.reg", true)]
    [InlineData(@"C:\Music\song.flac", false)]
    [InlineData(@"C:\Documents\notes.txt", false)]
    [InlineData("", false)]
    [InlineData("   ", false)]
    public void RequiresConfirmationForExecutableOrShellHandlerTypes(string path, bool expected)
    {
        Assert.Equal(expected, FileExecutionPolicy.RequiresConfirmation(path));
    }

    [Fact]
    public void DoesNotTreatDriveLetterAsAnAlternateDataStream()
    {
        Assert.True(FileExecutionPolicy.RequiresConfirmation(@"D:relative\setup.msi"));
    }

    [Fact]
    public void HandlesUnixSeparatorsWithoutRelyingOnTheHostOperatingSystem()
    {
        Assert.True(FileExecutionPolicy.RequiresConfirmation("/opt/tools/startup.sh.exe"));
    }
}
