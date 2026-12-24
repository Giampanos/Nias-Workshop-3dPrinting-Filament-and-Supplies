using System;
using System.Collections.Generic;
using System.Globalization;
using System.IO;
using System.Linq;
using System.Security.Cryptography;
using System.Text;
using System.Threading;
using System.Threading.Tasks;

namespace NiasWorkshop;

internal static class GoogleDriveSyncTime
{
    public static string FormatUtc(DateTimeOffset value) =>
        value.ToUniversalTime().ToString("yyyy-MM-dd'T'HH:mm:ss.fffffff'Z'", CultureInfo.InvariantCulture);

    public static bool TryParseUtc(string? text, out DateTimeOffset value)
    {
        value = default;
        if (string.IsNullOrWhiteSpace(text)) return false;
        if (DateTimeOffset.TryParse(text, CultureInfo.InvariantCulture,
                DateTimeStyles.AssumeUniversal | DateTimeStyles.AllowWhiteSpaces, out var parsed))
        {
            value = parsed.ToUniversalTime();
            return true;
        }
        if (DateTime.TryParse(text, CultureInfo.InvariantCulture,
                DateTimeStyles.AssumeUniversal | DateTimeStyles.AllowWhiteSpaces, out var legacy))
        {
            value = new DateTimeOffset(DateTime.SpecifyKind(legacy.ToUniversalTime(), DateTimeKind.Utc));
            return true;
        }
        return false;
    }
}

internal static class GoogleDriveSyncDiscovery
{
    public const string MyDriveFolderName = "My Drive";
    public const string SyncFolderName = "Nias Workshop";
    public const string SyncFileName = "NiasWorkshop-sync.json";
    public const string ManualSyncPathExample = @"My Drive\Nias Workshop\NiasWorkshop-sync.json";

    public static string BuildSyncPath(string myDriveRoot) =>
        Path.Combine(myDriveRoot, SyncFolderName, SyncFileName);

    public static string CreateDefaultSyncPath(string myDriveRoot)
    {
        var folder = Path.Combine(myDriveRoot, SyncFolderName);
        Directory.CreateDirectory(folder);
        return Path.Combine(folder, SyncFileName);
    }

    public static string PrepareManualSyncPath(string path)
    {
        var fullPath = Path.GetFullPath(path.Trim());
        var directory = Path.GetDirectoryName(fullPath);
        if (!string.IsNullOrWhiteSpace(directory)) Directory.CreateDirectory(directory);
        return fullPath;
    }

    // Pure candidate ordering: mounted <Drive>:\My Drive roots first, then the
    // two common Google Drive for Desktop user-profile locations.
    internal static IReadOnlyList<string> CandidateMyDriveRoots(
        string? userProfile,
        IEnumerable<string>? mountedDriveRoots,
        Func<string, bool>? directoryExists = null)
    {
        var exists = directoryExists ?? Directory.Exists;
        var results = new List<string>();
        var seen = new HashSet<string>(StringComparer.OrdinalIgnoreCase);
        void Add(string? root)
        {
            if (string.IsNullOrWhiteSpace(root)) return;
            var candidate = root!.Trim();
            if (!exists(candidate)) return;
            if (seen.Add(candidate)) results.Add(candidate);
        }

        foreach (var driveRoot in mountedDriveRoots ?? Enumerable.Empty<string>())
        {
            if (string.IsNullOrWhiteSpace(driveRoot)) continue;
            Add(Path.Combine(driveRoot, MyDriveFolderName));
        }
        if (!string.IsNullOrWhiteSpace(userProfile))
        {
            Add(Path.Combine(userProfile!, "Google Drive", MyDriveFolderName));
            Add(Path.Combine(userProfile!, MyDriveFolderName));
        }
        return results;
    }

    internal static IReadOnlyList<string> CandidateMyDriveRoots()
    {
        var driveRoots = new List<string>();
        try
        {
            foreach (var drive in DriveInfo.GetDrives())
            {
                try
                {
                    if (drive.IsReady) driveRoots.Add(drive.RootDirectory.FullName);
                }
                catch (Exception ex) when (ex is IOException || ex is UnauthorizedAccessException)
                {
                }
            }
        }
        catch (Exception ex) when (ex is IOException || ex is UnauthorizedAccessException || ex is PlatformNotSupportedException)
        {
        }
        var profile = Environment.GetFolderPath(Environment.SpecialFolder.UserProfile);
        if (string.IsNullOrWhiteSpace(profile)) profile = Environment.GetEnvironmentVariable("USERPROFILE") ?? "";
        return CandidateMyDriveRoots(profile, driveRoots);
    }

    public static bool TryAutoDetect(out string? syncFilePath, out string? error)
    {
        syncFilePath = null;
        error = null;
        var roots = CandidateMyDriveRoots();
        if (roots.Count == 0)
        {
            error = "Google Drive for Desktop was not found. Install and sign in to Google Drive for Desktop, " +
                    "or use Choose file... to pick a .json sync file manually.";
            return false;
        }

        string? lastError = null;
        foreach (var root in roots)
        {
            try
            {
                syncFilePath = CreateDefaultSyncPath(root);
                return true;
            }
            catch (Exception ex) when (ex is IOException || ex is UnauthorizedAccessException ||
                                       ex is ArgumentException || ex is NotSupportedException)
            {
                lastError = ex.Message;
            }
        }
        error = "Google Drive for Desktop was found, but the Nias Workshop folder could not be created." +
                (string.IsNullOrWhiteSpace(lastError) ? "" : " " + lastError) +
                " Use Choose file... to pick a .json sync file manually.";
        return false;
    }
}

internal sealed class SyncFileContent
{
    public string Json { get; set; } = "";
    public DateTimeOffset ExportedAtUtc { get; set; }
    public InventoryData Data { get; set; } = new();
}

internal static class GoogleDriveSyncFile
{
    public const int RetryAttempts = 3;
    public const int RetryDelayMs = 300;
    public const long MaxFileBytes = 50L * 1024 * 1024;

    internal static T WithRetry<T>(Func<T> action)
    {
        for (var attempt = 1; ; attempt++)
        {
            try
            {
                return action();
            }
            catch (IOException) when (attempt < RetryAttempts)
            {
                Thread.Sleep(RetryDelayMs);
            }
        }
    }

    internal static void WithRetry(Action action) =>
        WithRetry<object?>(() =>
        {
            action();
            return null;
        });

    public static string ReadAllText(string path)
    {
        return WithRetry(() =>
        {
            var info = new FileInfo(path);
            if (!info.Exists) throw new FileNotFoundException("The Google Drive sync file does not exist.", path);
            if (info.Length > MaxFileBytes)
                throw new InvalidDataException("The Google Drive sync file is too large to be a Nias Workshop backup file.");
            if (info.Length == 0)
                throw new InvalidDataException("The Google Drive sync file is empty.");
            return File.ReadAllText(path, Encoding.UTF8);
        });
    }

    public static void WriteAtomic(string path, string json)
    {
        var fullPath = Path.GetFullPath(path);
        var directory = Path.GetDirectoryName(fullPath);
        if (!string.IsNullOrWhiteSpace(directory)) Directory.CreateDirectory(directory);
        var tempPath = fullPath + ".tmp";
        try
        {
            try
            {
                WithRetry(() =>
                {
                    var bytes = Encoding.UTF8.GetBytes(json);
                    using (var stream = new FileStream(tempPath, FileMode.Create, FileAccess.Write, FileShare.None))
                    {
                        stream.Write(bytes, 0, bytes.Length);
                        stream.Flush(flushToDisk: true);
                    }

                    if (File.Exists(fullPath))
                    {
                        try
                        {
                            File.Replace(tempPath, fullPath, null);
                        }
                        catch (Exception ex) when (ex is PlatformNotSupportedException || ex is NotSupportedException)
                        {
                            // File.Replace needs a filesystem with replace support; keep a safe fallback.
                            File.Copy(tempPath, fullPath, overwrite: true);
                            File.Delete(tempPath);
                        }
                    }
                    else
                    {
                        File.Move(tempPath, fullPath);
                    }
                });
            }
            catch (Exception ex) when ((ex is IOException || ex is UnauthorizedAccessException) && File.Exists(tempPath))
            {
                // Virtual Drive folders (and non-NTFS volumes) can reject ReplaceFile with a
                // generic IOException; retries above already covered transient sharing locks.
                File.Copy(tempPath, fullPath, overwrite: true);
                File.Delete(tempPath);
            }
        }
        finally
        {
            try
            {
                if (File.Exists(tempPath)) File.Delete(tempPath);
            }
            catch (Exception ex) when (ex is IOException || ex is UnauthorizedAccessException)
            {
            }
        }
    }

    public static SyncFileContent ReadSyncFile(string path) =>
        ParseSyncContent(ReadAllText(path));

    public static SyncFileContent ParseSyncContent(string json)
    {
        var document = EmbeddedStore.ParseBackupJson(json);
        if (!GoogleDriveSyncTime.TryParseUtc(document.ExportedAtUtc, out var exportedAt))
            throw new InvalidDataException("The Google Drive sync file does not have a valid ExportedAtUtc timestamp.");
        return new SyncFileContent
        {
            Json = json,
            ExportedAtUtc = exportedAt,
            Data = document.Data
        };
    }

    public static string ComputeSha256(string content)
    {
        using var sha = SHA256.Create();
        var hash = sha.ComputeHash(Encoding.UTF8.GetBytes(content));
        return BitConverter.ToString(hash).Replace("-", "");
    }
}

internal enum GoogleDriveSyncResultKind
{
    None,
    Pushed,
    Pulled,
    Error
}

internal sealed class GoogleDriveSyncResult
{
    public GoogleDriveSyncResultKind Kind { get; set; }
    public string Message { get; set; } = "";
    public string FilePath { get; set; } = "";
    public DateTimeOffset? LastSyncedUtc { get; set; }
    public DateTimeOffset? RemoteExportedAtUtc { get; set; }
    public bool Success => Kind != GoogleDriveSyncResultKind.Error;

    public static GoogleDriveSyncResult None(string filePath, DateTimeOffset? lastSyncedUtc, string message) => new()
    {
        Kind = GoogleDriveSyncResultKind.None,
        FilePath = filePath,
        LastSyncedUtc = lastSyncedUtc,
        Message = message
    };

    public static GoogleDriveSyncResult Pushed(string filePath, DateTimeOffset exportedAtUtc, string message) => new()
    {
        Kind = GoogleDriveSyncResultKind.Pushed,
        FilePath = filePath,
        LastSyncedUtc = exportedAtUtc,
        RemoteExportedAtUtc = exportedAtUtc,
        Message = message
    };

    public static GoogleDriveSyncResult Pulled(string filePath, DateTimeOffset lastSyncedUtc, DateTimeOffset remoteExportedAtUtc, string message) => new()
    {
        Kind = GoogleDriveSyncResultKind.Pulled,
        FilePath = filePath,
        LastSyncedUtc = lastSyncedUtc,
        RemoteExportedAtUtc = remoteExportedAtUtc,
        Message = message
    };

    public static GoogleDriveSyncResult Error(string filePath, string message) => new()
    {
        Kind = GoogleDriveSyncResultKind.Error,
        FilePath = filePath,
        Message = message
    };
}

// Serializes file reads/writes with one SemaphoreSlim(1, 1), owns the
// FileSystemWatcher and keeps a short self-write hash/timestamp guard.
internal sealed class GoogleDriveSyncService : IDisposable
{
    private static readonly TimeSpan SelfWriteWindow = TimeSpan.FromSeconds(10);
    private const double NewerToleranceSeconds = 2.0;

    private readonly SemaphoreSlim syncGate = new(1, 1);
    private readonly object watcherLock = new();
    private readonly object selfWriteLock = new();
    private FileSystemWatcher? watcher;
    private string? lastSelfWriteHash;
    private DateTimeOffset lastSelfWriteUtc;
    private int disposed;

    public event Action? RemoteFileChanged;
    public event Action<Exception>? WatcherError;

    public void ConfigureWatcher(string? path)
    {
        lock (watcherLock)
        {
            DisposeWatcherLocked();
            if (Volatile.Read(ref disposed) != 0 || string.IsNullOrWhiteSpace(path)) return;
            try
            {
                var fullPath = Path.GetFullPath(path!);
                var directory = Path.GetDirectoryName(fullPath);
                var fileName = Path.GetFileName(fullPath);
                if (string.IsNullOrWhiteSpace(directory) || string.IsNullOrWhiteSpace(fileName)) return;
                if (!Directory.Exists(directory)) Directory.CreateDirectory(directory);

                var next = new FileSystemWatcher(directory, fileName)
                {
                    NotifyFilter = NotifyFilters.FileName | NotifyFilters.LastWrite |
                                   NotifyFilters.CreationTime | NotifyFilters.Size,
                    IncludeSubdirectories = false,
                    EnableRaisingEvents = false
                };
                next.Created += OnWatcherFileEvent;
                next.Changed += OnWatcherFileEvent;
                next.Renamed += OnWatcherRenamed;
                next.Error += OnWatcherError;
                watcher = next;
                next.EnableRaisingEvents = true;
            }
            catch (Exception ex) when (ex is IOException || ex is UnauthorizedAccessException ||
                                       ex is ArgumentException || ex is PlatformNotSupportedException)
            {
                DisposeWatcherLocked();
                WatcherError?.Invoke(ex);
            }
        }
    }

    public void RecordSelfWrite(string json)
    {
        var hash = GoogleDriveSyncFile.ComputeSha256(json);
        lock (selfWriteLock)
        {
            lastSelfWriteHash = hash;
            lastSelfWriteUtc = DateTimeOffset.UtcNow;
        }
    }

    public bool IsRecentSelfWrite(string json)
    {
        lock (selfWriteLock)
        {
            if (string.IsNullOrEmpty(lastSelfWriteHash)) return false;
            if (DateTimeOffset.UtcNow - lastSelfWriteUtc > SelfWriteWindow) return false;
            return string.Equals(GoogleDriveSyncFile.ComputeSha256(json), lastSelfWriteHash, StringComparison.OrdinalIgnoreCase);
        }
    }

    public Task<GoogleDriveSyncResult> PushNowAsync(string path, Func<InventoryData> getLocalData)
    {
        if (string.IsNullOrWhiteSpace(path))
            return Task.FromResult(GoogleDriveSyncResult.Error("", "No Google Drive sync file is configured."));
        return RunExclusiveAsync(async () =>
        {
            var fullPath = Path.GetFullPath(path);
            return await PushCoreAsync(fullPath, getLocalData()).ConfigureAwait(true);
        });
    }

    public Task<GoogleDriveSyncResult> PullNowAsync(string path, Func<InventoryData, Task<bool>> applyImport)
    {
        if (string.IsNullOrWhiteSpace(path))
            return Task.FromResult(GoogleDriveSyncResult.Error("", "No Google Drive sync file is configured."));
        return RunExclusiveAsync(async () =>
        {
            var fullPath = Path.GetFullPath(path);
            if (!File.Exists(fullPath))
                return GoogleDriveSyncResult.Error(fullPath, "The Google Drive sync file does not exist yet. Use Push to Drive to create it.");
            var content = await Task.Run(() => GoogleDriveSyncFile.ReadSyncFile(fullPath)).ConfigureAwait(true);
            var applied = await applyImport(content.Data).ConfigureAwait(true);
            if (!applied)
                return GoogleDriveSyncResult.Error(fullPath, "The Google Drive data could not be saved into the local inventory.");
            var now = DateTimeOffset.UtcNow;
            var syncedAt = content.ExportedAtUtc > now ? content.ExportedAtUtc : now;
            return GoogleDriveSyncResult.Pulled(fullPath, syncedAt, content.ExportedAtUtc,
                "Pulled the Google Drive sync file into this PC.");
        });
    }

    public Task<GoogleDriveSyncResult> SmartSyncAsync(
        string path,
        Func<InventoryData> getLocalData,
        Func<DateTimeOffset?> getLastSyncedUtc,
        Func<DateTimeOffset?> getLocalChangedUtc,
        Func<InventoryData, Task<bool>> applyImport)
    {
        if (string.IsNullOrWhiteSpace(path))
            return Task.FromResult(GoogleDriveSyncResult.Error("", "No Google Drive sync file is configured."));
        return RunExclusiveAsync(async () =>
        {
            var fullPath = Path.GetFullPath(path);
            if (!File.Exists(fullPath))
                return await PushCoreAsync(fullPath, getLocalData()).ConfigureAwait(true);

            var content = await Task.Run(() => GoogleDriveSyncFile.ReadSyncFile(fullPath)).ConfigureAwait(true);
            var lastSynced = getLastSyncedUtc();
            var remoteExported = content.ExportedAtUtc;
            if (lastSynced is null || (remoteExported - lastSynced.Value).TotalSeconds > NewerToleranceSeconds)
            {
                var applied = await applyImport(content.Data).ConfigureAwait(true);
                if (!applied)
                    return GoogleDriveSyncResult.Error(fullPath, "The newer Google Drive data could not be imported into the local inventory.");
                var now = DateTimeOffset.UtcNow;
                var syncedAt = remoteExported > now ? remoteExported : now;
                return GoogleDriveSyncResult.Pulled(fullPath, syncedAt, remoteExported,
                    "Imported newer inventory from Google Drive.");
            }

            var localChanged = getLocalChangedUtc();
            if (localChanged is DateTimeOffset changed && changed > lastSynced.Value)
                return await PushCoreAsync(fullPath, getLocalData()).ConfigureAwait(true);

            return GoogleDriveSyncResult.None(fullPath, lastSynced, "Google Drive sync is already up to date.");
        });
    }

    // Auto-pull path for FileSystemWatcher events: ignores our own recent write,
    // validates the JSON, and only imports if the remote export is newer.
    public Task<GoogleDriveSyncResult> PullIfChangedAsync(
        string path,
        Func<DateTimeOffset?> getLastSyncedUtc,
        Func<InventoryData, Task<bool>> applyImport)
    {
        if (string.IsNullOrWhiteSpace(path))
            return Task.FromResult(GoogleDriveSyncResult.None("", getLastSyncedUtc(), "No sync file configured."));
        return RunExclusiveAsync(async () =>
        {
            var fullPath = Path.GetFullPath(path);
            if (!File.Exists(fullPath))
                return GoogleDriveSyncResult.None(fullPath, getLastSyncedUtc(), "The sync file was removed.");
            var raw = await Task.Run(() => GoogleDriveSyncFile.ReadAllText(fullPath)).ConfigureAwait(true);
            if (IsRecentSelfWrite(raw))
                return GoogleDriveSyncResult.None(fullPath, getLastSyncedUtc(), "Ignored this PC's own Google Drive write.");
            var content = await Task.Run(() => GoogleDriveSyncFile.ParseSyncContent(raw)).ConfigureAwait(true);
            var lastSynced = getLastSyncedUtc();
            var remoteExported = content.ExportedAtUtc;
            if (lastSynced is not null && remoteExported <= lastSynced.Value)
                return GoogleDriveSyncResult.None(fullPath, lastSynced, "Remote file is not newer than the last sync.");

            var applied = await applyImport(content.Data).ConfigureAwait(true);
            if (!applied)
                return GoogleDriveSyncResult.Error(fullPath, "The Google Drive data could not be imported into the local inventory.");
            var now = DateTimeOffset.UtcNow;
            var syncedAt = remoteExported > now ? remoteExported : now;
            return GoogleDriveSyncResult.Pulled(fullPath, syncedAt, remoteExported,
                "Pulled a newer Google Drive change.");
        });
    }

    private async Task<GoogleDriveSyncResult> PushCoreAsync(string fullPath, InventoryData data)
    {
        var exportedAt = DateTimeOffset.UtcNow;
        var json = EmbeddedStore.SerializeBackupJson(data, exportedAt);
        await Task.Run(() => GoogleDriveSyncFile.WriteAtomic(fullPath, json)).ConfigureAwait(true);
        RecordSelfWrite(json);
        return GoogleDriveSyncResult.Pushed(fullPath, exportedAt,
            "Pushed local inventory to Google Drive.");
    }

    private async Task<GoogleDriveSyncResult> RunExclusiveAsync(Func<Task<GoogleDriveSyncResult>> action)
    {
        if (Volatile.Read(ref disposed) != 0)
            return GoogleDriveSyncResult.Error("", "Google Drive sync is closed.");
        var acquired = false;
        try
        {
            await syncGate.WaitAsync().ConfigureAwait(true);
            acquired = true;
            if (Volatile.Read(ref disposed) != 0)
                return GoogleDriveSyncResult.Error("", "Google Drive sync is closed.");
            return await action().ConfigureAwait(true);
        }
        catch (ObjectDisposedException)
        {
            return GoogleDriveSyncResult.Error("", "Google Drive sync is closed.");
        }
        catch (Exception ex)
        {
            return GoogleDriveSyncResult.Error("", DescribeError(ex));
        }
        finally
        {
            if (acquired)
            {
                try
                {
                    syncGate.Release();
                }
                catch (ObjectDisposedException)
                {
                }
            }
        }
    }

    private static string DescribeError(Exception ex) =>
        ex is InvalidDataException ? ex.Message :
        ex is FileNotFoundException ? "The Google Drive sync file was not found." :
        ex is UnauthorizedAccessException ? "Windows denied access to the Google Drive sync file. " + ex.Message :
        ex is IOException ? "The Google Drive sync file is busy or unavailable. " + ex.Message :
        "Google Drive sync failed. " + ex.Message;

    private void OnWatcherFileEvent(object sender, FileSystemEventArgs e)
    {
        if (Volatile.Read(ref disposed) != 0) return;
        RemoteFileChanged?.Invoke();
    }

    private void OnWatcherRenamed(object sender, RenamedEventArgs e) => OnWatcherFileEvent(sender, e);

    private void OnWatcherError(object sender, ErrorEventArgs e)
    {
        if (Volatile.Read(ref disposed) != 0) return;
        WatcherError?.Invoke(e.GetException() ?? new IOException("The Google Drive sync watcher reported an error."));
    }

    private void DisposeWatcherLocked()
    {
        if (watcher is null) return;
        try
        {
            watcher.EnableRaisingEvents = false;
            watcher.Created -= OnWatcherFileEvent;
            watcher.Changed -= OnWatcherFileEvent;
            watcher.Renamed -= OnWatcherRenamed;
            watcher.Error -= OnWatcherError;
            watcher.Dispose();
        }
        catch (Exception ex) when (ex is IOException || ex is UnauthorizedAccessException || ex is ObjectDisposedException)
        {
        }
        finally
        {
            watcher = null;
        }
    }

    public void Dispose()
    {
        if (Interlocked.Exchange(ref disposed, 1) != 0) return;
        lock (watcherLock) DisposeWatcherLocked();
        lock (selfWriteLock) lastSelfWriteHash = null;
        try
        {
            syncGate.Dispose();
        }
        catch (ObjectDisposedException)
        {
        }
    }
}
