using System;
using System.Diagnostics;
using System.Globalization;
using System.IO;
using System.Net;
using System.Reflection;
using System.Runtime.InteropServices;
using System.Threading;
using Microsoft.Win32.SafeHandles;

namespace NiasWorkshop;

// Downloads and applies a newer release. Network access happens only after the
// user accepts an update. The downloaded file is checked against the SHA-256
// digest published by GitHub before it is allowed to replace the running EXE.
internal static class UpdateInstaller
{
    public static string DownloadFolder =>
        Path.Combine(Path.GetTempPath(), "NiasWorkshopUpdate");

    public static string BuildDownloadPath(string? version, int processId = 0)
    {
        var safeVersion = UpdateChecker.NormalizeVersion(version);
        if (safeVersion.Length == 0) safeVersion = "latest";
        foreach (var invalid in Path.GetInvalidFileNameChars())
            safeVersion = safeVersion.Replace(invalid, '_');
        if (safeVersion.Length > 40) safeVersion = safeVersion.Substring(0, 40);
        if (processId <= 0)
        {
            using var process = Process.GetCurrentProcess();
            processId = process.Id;
        }
        return Path.Combine(DownloadFolder,
            "NiasWorkshopUpdate-" + safeVersion + "-" +
            processId.ToString(CultureInfo.InvariantCulture) + ".exe");
    }

    public static string Download(string url, string destinationPath, Action<int>? progress)
    {
        if (!UpdateChecker.IsAllowedDownloadUrl(url))
            throw new InvalidOperationException("The update download URL is not a GitHub HTTPS URL.");

        var partPath = destinationPath + ".part";
        try
        {
            var folder = Path.GetDirectoryName(destinationPath);
            if (!string.IsNullOrEmpty(folder)) Directory.CreateDirectory(folder);
            if (File.Exists(partPath)) File.Delete(partPath);
            if (File.Exists(destinationPath)) File.Delete(destinationPath);

            try { ServicePointManager.SecurityProtocol |= SecurityProtocolType.Tls12; }
            catch { }

            var request = (HttpWebRequest)WebRequest.Create(url);
            request.Method = "GET";
            request.UserAgent = "NiasWorkshop/" + AppInfo.ReleaseVersion();
            request.Accept = "application/octet-stream";
            request.Timeout = 30000;
            request.ReadWriteTimeout = 30000;
            request.AutomaticDecompression = DecompressionMethods.GZip | DecompressionMethods.Deflate;

            using (var response = (HttpWebResponse)request.GetResponse())
            using (var input = response.GetResponseStream())
            using (var output = new FileStream(partPath, FileMode.Create, FileAccess.Write, FileShare.None))
            {
                long total = response.ContentLength;
                long received = 0;
                var buffer = new byte[81920];
                var lastPercent = -1;
                int read;
                while ((read = input.Read(buffer, 0, buffer.Length)) > 0)
                {
                    output.Write(buffer, 0, read);
                    received += read;
                    if (progress is not null)
                    {
                        var percent = total > 0
                            ? (int)Math.Min(100L, received * 100L / total)
                            : 0;
                        if (percent != lastPercent)
                        {
                            lastPercent = percent;
                            progress(percent);
                        }
                    }
                }
            }

            if (File.Exists(destinationPath)) File.Delete(destinationPath);
            File.Move(partPath, destinationPath);
            progress?.Invoke(100);
            return destinationPath;
        }
        catch
        {
            try { if (File.Exists(partPath)) File.Delete(partPath); }
            catch { }
            throw;
        }
    }

    public static bool Sha256Matches(string? path, string? expectedSha256)
    {
        if (string.IsNullOrWhiteSpace(path) || !File.Exists(path)) return false;
        var expected = UpdateChecker.NormalizeSha256(expectedSha256);
        if (expected.Length != 64) return false;
        try
        {
            var actual = Diagnostics.Sha256File(path!);
            return string.Equals(actual, expected, StringComparison.OrdinalIgnoreCase);
        }
        catch
        {
            return false;
        }
    }

    public static string? Validate(string? path, string expectedVersion, string expectedSha256)
    {
        if (string.IsNullOrWhiteSpace(path) || !File.Exists(path))
            return "The downloaded update file is missing.";

        long length;
        try { length = new FileInfo(path!).Length; }
        catch { return "The downloaded update file could not be read."; }
        if (length < 100000)
            return "The downloaded update file looks incomplete.";

        var expected = UpdateChecker.NormalizeSha256(expectedSha256);
        if (expected.Length != 64)
            return "The latest release did not publish a SHA-256 digest, so the update could not be verified.";
        if (!Sha256Matches(path, expected))
            return "The downloaded update failed its SHA-256 integrity check. Try updating again later.";

        string fileVersion;
        try { fileVersion = FileVersionInfo.GetVersionInfo(path!).FileVersion ?? ""; }
        catch { return "The downloaded update file could not be read."; }
        if (fileVersion.Length == 0)
            return "The downloaded update file has no version information.";
        if (UpdateChecker.CompareVersions(fileVersion, expectedVersion) < 0)
            return "The downloaded update is older than the announced release.";
        return null;
    }

    public static void ApplyUpdateAndRestart(string downloadedPath, string targetPath)
    {
        if (string.IsNullOrWhiteSpace(downloadedPath) || !File.Exists(downloadedPath))
            throw new FileNotFoundException("The downloaded update file is missing.", downloadedPath);

        var folder = Path.GetDirectoryName(downloadedPath);
        int pid;
        using (var process = Process.GetCurrentProcess()) pid = process.Id;
        var info = new ProcessStartInfo
        {
            FileName = downloadedPath,
            Arguments = "--apply-update \"" + (targetPath ?? "") + "\" " +
                pid.ToString(CultureInfo.InvariantCulture),
            UseShellExecute = false,
            WorkingDirectory = string.IsNullOrEmpty(folder) ? Environment.CurrentDirectory : folder
        };
        if (Process.Start(info) is null)
            throw new InvalidOperationException("The updater process did not start.");
    }

    public static bool ApplyUpdate(string? targetPath, int waitingProcessId)
    {
        try
        {
            if (string.IsNullOrWhiteSpace(targetPath)) return false;
            var fullTarget = Path.GetFullPath(targetPath!);
            var self = Assembly.GetExecutingAssembly().Location ?? "";
            if (self.Length == 0 || !File.Exists(self)) return false;
            if (string.Equals(Path.GetFullPath(self), fullTarget, StringComparison.OrdinalIgnoreCase))
                return false;

            if (waitingProcessId > 0)
            {
                try
                {
                    using var running = Process.GetProcessById(waitingProcessId);
                    if (!running.WaitForExit(60000)) return false;
                }
                catch (ArgumentException)
                {
                    // The old process already exited.
                }
            }

            if (!CopyUpdate(self, fullTarget)) return false;
            return StartTarget(fullTarget);
        }
        catch
        {
            return false;
        }
    }

    internal static bool CopyUpdate(string sourcePath, string targetPath)
    {
        if (!File.Exists(sourcePath) || !File.Exists(targetPath)) return false;
        byte[] sourceBytes;
        try { sourceBytes = File.ReadAllBytes(sourcePath); }
        catch { return false; }

        for (var attempt = 0; attempt < 30; attempt++)
        {
            try
            {
                var originalBytes = File.ReadAllBytes(targetPath);
                ReplaceTargetBytes(targetPath, sourceBytes, originalBytes);
                return true;
            }
            catch (IOException)
            {
                Thread.Sleep(500);
            }
            catch (UnauthorizedAccessException)
            {
                Thread.Sleep(500);
            }
        }
        return false;
    }

    // Writes the new PE bytes into the existing EXE's default data stream
    // instead of deleting/replacing the file. Named NTFS alternate data
    // streams (inventory, history, backups) and the file's ACL stay attached.
    private static void ReplaceTargetBytes(string targetPath, byte[] newBytes, byte[] originalBytes)
    {
        var modified = false;
        try
        {
            using var handle = CreateFileW(targetPath, 0x40000000u, 0x00000007u,
                IntPtr.Zero, 3u, 0x00000080u, IntPtr.Zero);
            if (handle.IsInvalid)
                throw new IOException("Could not open the target EXE for update (Win32 error " +
                    Marshal.GetLastWin32Error() + ").");
            using var stream = new FileStream(handle, FileAccess.Write);
            modified = true;
            stream.SetLength(0);
            stream.Write(newBytes, 0, newBytes.Length);
            stream.Flush(flushToDisk: true);
        }
        catch
        {
            if (modified)
            {
                try { WriteTargetBytes(targetPath, originalBytes); }
                catch { }
            }
            throw;
        }
    }

    private static void WriteTargetBytes(string targetPath, byte[] bytes)
    {
        using var handle = CreateFileW(targetPath, 0x40000000u, 0x00000007u,
            IntPtr.Zero, 3u, 0x00000080u, IntPtr.Zero);
        if (handle.IsInvalid)
            throw new IOException("Could not open the target EXE for update (Win32 error " +
                Marshal.GetLastWin32Error() + ").");
        using var stream = new FileStream(handle, FileAccess.Write);
        stream.SetLength(0);
        stream.Write(bytes, 0, bytes.Length);
        stream.Flush(flushToDisk: true);
    }

    [DllImport("kernel32.dll", CharSet = CharSet.Unicode, SetLastError = true, EntryPoint = "CreateFileW")]
    private static extern SafeFileHandle CreateFileW(string fileName, uint desiredAccess, uint shareMode,
        IntPtr securityAttributes, uint creationDisposition, uint flagsAndAttributes, IntPtr templateFile);

    private static bool StartTarget(string targetPath)
    {
        var folder = Path.GetDirectoryName(targetPath);
        var info = new ProcessStartInfo
        {
            FileName = targetPath,
            UseShellExecute = true,
            WorkingDirectory = string.IsNullOrEmpty(folder) ? Environment.CurrentDirectory : folder
        };
        return Process.Start(info) is not null;
    }

    public static string CurrentVersion() => AppInfo.ReleaseVersion();

    public static void CleanupOldDownloads()
    {
        try
        {
            if (!Directory.Exists(DownloadFolder)) return;
            string current;
            try { current = Assembly.GetExecutingAssembly().Location ?? ""; }
            catch { current = ""; }
            var cutoff = DateTime.UtcNow.AddDays(-1);
            foreach (var pattern in new[] { "*.exe", "*.part" })
            {
                foreach (var file in Directory.GetFiles(DownloadFolder, pattern))
                {
                    if (current.Length > 0 &&
                        string.Equals(Path.GetFullPath(file), Path.GetFullPath(current), StringComparison.OrdinalIgnoreCase))
                        continue;
                    try
                    {
                        if (File.GetLastWriteTimeUtc(file) < cutoff) File.Delete(file);
                    }
                    catch { }
                }
            }
        }
        catch { }
    }
}
