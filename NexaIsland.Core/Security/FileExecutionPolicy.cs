using System.IO;

namespace NexaIsland.Core.Security;

/// <summary>
/// Identifies File Shelf paths that may launch code, scripts or shell handlers.
/// It is intentionally conservative: false positives ask the user before launch.
/// </summary>
public static class FileExecutionPolicy
{
    private static readonly HashSet<string> ExecutableExtensions = new(StringComparer.OrdinalIgnoreCase)
    {
        ".exe", ".bat", ".cmd", ".com", ".scr", ".pif", ".msi", ".msp",
        ".ps1", ".psm1", ".psd1", ".vbs", ".vbe", ".js", ".jse", ".wsf", ".wsh", ".hta",
        ".cpl", ".msc", ".reg", ".lnk", ".url", ".application", ".jar", ".scf", ".gadget",
        ".py", ".pyw", ".sh", ".bash", ".zsh", ".fish", ".pl", ".rb", ".php", ".lua", ".ahk", ".au3",
        ".chm", ".docm", ".dotm", ".xlsm", ".xltm", ".pptm", ".ppam", ".xlam", ".xll"
    };

    /// <summary>
    /// Returns true for executable, script, installer, shortcut and shell-handler file types.
    /// Handles Windows trailing dots/spaces and NTFS alternate data stream suffixes.
    /// </summary>
    public static bool RequiresConfirmation(string? path)
    {
        if (string.IsNullOrWhiteSpace(path))
            return false;

        var trimmedPath = path.Trim().TrimEnd('\\', '/');
        if (trimmedPath.Length == 0)
            return false;

        var separatorIndex = Math.Max(trimmedPath.LastIndexOf('\\'), trimmedPath.LastIndexOf('/'));
        var fileName = trimmedPath[(separatorIndex + 1)..];

        // A colon in a file name introduces an NTFS alternate data stream. Preserve
        // the drive-relative form "C:filename.exe", but inspect the base file name
        // for paths such as "tool.exe:payload.txt" and "tool.exe::$DATA".
        var colonIndex = fileName.IndexOf(':');
        var isDriveRelative = colonIndex == 1 &&
            fileName.Length > 2 &&
            (fileName[0] is >= 'A' and <= 'Z' or >= 'a' and <= 'z');
        if (colonIndex >= 0 && !isDriveRelative)
            fileName = fileName[..colonIndex];

        // Win32 path handling ignores trailing dots/spaces on ordinary file names.
        fileName = fileName.TrimEnd(' ', '.');
        if (fileName.Length == 0)
            return false;

        var extension = Path.GetExtension(fileName);
        return ExecutableExtensions.Contains(extension);
    }
}
