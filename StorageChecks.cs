using System;
using System.IO;
using System.Text;

namespace NiasWorkshop;

// Inventory lives in NTFS alternate data streams, so warn when the EXE is on a
// volume or folder that is likely to strip or duplicate them.
internal static class StorageChecks
{
    private static readonly string[] CloudFolders =
    [
        "onedrive", "dropbox", "google drive", "googledrive", "icloud drive", "box sync", "pcloud", "mega"
    ];

    public static string? DescribeIssue(string? path)
    {
        if (string.IsNullOrWhiteSpace(path)) return null;
        string fileSystem;
        try
        {
            fileSystem = ProbeFileSystem(path!) ?? "";
        }
        catch (Exception ex) when (ex is IOException || ex is UnauthorizedAccessException || ex is ArgumentException || ex is PlatformNotSupportedException)
        {
            fileSystem = "";
        }
        return DescribeIssue(path, fileSystem);
    }

    internal static string? DescribeIssue(string? path, string? fileSystem)
    {
        if (string.IsNullOrWhiteSpace(path)) return null;
        if (path!.StartsWith(@"\\", StringComparison.Ordinal))
            return "This EXE is opened from a network path. Network shares often cannot keep the inventory data streams; keep the EXE on a local NTFS drive.";
        foreach (var folder in CloudFolders)
        {
            if (path.IndexOf(folder, StringComparison.OrdinalIgnoreCase) >= 0)
                return "This EXE is inside a cloud-synced folder. Some sync services drop or duplicate the inventory data streams; keep a copy on a local NTFS drive and export backups.";
        }
        if (!string.IsNullOrWhiteSpace(fileSystem) &&
            !string.Equals(fileSystem, "NTFS", StringComparison.OrdinalIgnoreCase) &&
            !string.Equals(fileSystem, "ReFS", StringComparison.OrdinalIgnoreCase))
        {
            return $"This EXE is on a {fileSystem} volume. Inventory is stored in NTFS data streams, which this volume may not keep.";
        }
        return null;
    }

    internal static string? ProbeFileSystem(string path)
    {
        var root = new StringBuilder(261);
        if (!GetVolumePathNameW(path, root, root.Capacity)) return null;
        var fileSystem = new StringBuilder(261);
        if (!GetVolumeInformationW(root.ToString(), null, 0, out _, out _, out _, fileSystem, fileSystem.Capacity))
            return null;
        return fileSystem.ToString();
    }

    [System.Runtime.InteropServices.DllImport("kernel32.dll", CharSet = System.Runtime.InteropServices.CharSet.Unicode, SetLastError = true)]
    private static extern bool GetVolumePathNameW(string fileName, StringBuilder volumePathName, int bufferLength);

    [System.Runtime.InteropServices.DllImport("kernel32.dll", CharSet = System.Runtime.InteropServices.CharSet.Unicode, SetLastError = true)]
    private static extern bool GetVolumeInformationW(string rootPathName, StringBuilder? volumeNameBuffer, int volumeNameSize,
        out uint volumeSerialNumber, out uint maximumComponentLength, out uint fileSystemFlags,
        StringBuilder fileSystemNameBuffer, int fileSystemNameSize);
}
