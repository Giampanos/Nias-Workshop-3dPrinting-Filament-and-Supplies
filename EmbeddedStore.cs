using System;
using System.Collections.Generic;
using System.Globalization;
using System.IO;
using System.Linq;
using System.Runtime.InteropServices;
using System.Text;
using System.Web.Script.Serialization;
using System.Windows.Forms;
using Microsoft.Win32;
using Microsoft.Win32.SafeHandles;

namespace NiasWorkshop;

// Windows alternate data stream: one visible EXE, with inventory attached to it.
// ADS requires NTFS and may be stripped by non-NTFS copy/archive/cloud workflows.
internal static class EmbeddedStore
{
    private const string StreamA = ":NiasInventoryA";
    private const string StreamB = ":NiasInventoryB";
    private const string BackupStreamPrefix = ":NiasBackup";
    private const int BackupSlotCount = 10;
    private const string BackupFileFormat = "NiasWorkshopInventoryBackup";
    private const int BackupFileVersion = 1;
    private const long MaxBackupFileBytes = 50L * 1024 * 1024;
    private static readonly JavaScriptSerializer Serializer = new() { MaxJsonLength = int.MaxValue };
    private static string Executable => Application.ExecutablePath;

    internal sealed class BackupItem
    {
        public int Slot { get; set; }
        public long Generation { get; set; }
        public DateTime? SavedAtUtc { get; set; }
        public InventoryData Data { get; set; } = new();
    }

    internal sealed class LoadResult
    {
        public InventoryData Data { get; set; } = new();
        public long Generation { get; set; }
        public DateTime? SavedAtUtc { get; set; }
        public bool HasInventoryStreams { get; set; }
        public bool HasStreamData { get; set; }
    }

    internal sealed class BackupDocument
    {
        public string Format { get; set; } = "";
        public int Version { get; set; }
        public string ExportedAtUtc { get; set; } = "";
        public InventoryData Data { get; set; } = new();
    }

    internal sealed class SaveResult
    {
        public long Generation { get; set; }
        public long? ConflictGeneration { get; set; }
        public bool Conflict => ConflictGeneration.HasValue;
    }

    public static LoadResult LoadWithStatus()
    {
        var a = Read(StreamA);
        var b = Read(StreamB);
        var candidates = new[] { a, b }.Where(x => x is not null).OrderByDescending(x => x!.Generation).ToList();
        var newest = candidates.FirstOrDefault();
        var data = newest?.Data ?? new InventoryData();
        NormalizeInventory(data);
        return new LoadResult
        {
            Data = data,
            Generation = newest?.Generation ?? 0,
            SavedAtUtc = ParseSavedAtUtc(newest?.SavedAtUtc),
            HasInventoryStreams = newest is not null,
            HasStreamData = a is not null || b is not null || StreamExists(StreamA) || StreamExists(StreamB)
        };
    }

    public static InventoryData Load() => LoadWithStatus().Data;

    public static InventoryData Clone(InventoryData data)
    {
        var json = Serializer.Serialize(data);
        var clone = Serializer.Deserialize<InventoryData>(json) ?? new InventoryData();
        NormalizeInventory(clone);
        return clone;
    }

    public static void ExportBackupFile(InventoryData data, string path)
    {
        var file = new BackupFile
        {
            Format = BackupFileFormat,
            Version = BackupFileVersion,
            ExportedAtUtc = DateTime.UtcNow.ToString("O"),
            Data = Clone(data)
        };
        var json = Serializer.Serialize(file);
        var fullPath = Path.GetFullPath(path);
        var directory = Path.GetDirectoryName(fullPath);
        var temp = Path.Combine(directory ?? ".", Path.GetFileName(fullPath) + ".tmp-" + Guid.NewGuid().ToString("N"));
        try
        {
            File.WriteAllText(temp, json, new UTF8Encoding(encoderShouldEmitUTF8Identifier: false));
            if (File.Exists(fullPath))
            {
                try
                {
                    File.Replace(temp, fullPath, null);
                }
                catch (Exception ex) when (ex is IOException || ex is PlatformNotSupportedException || ex is UnauthorizedAccessException)
                {
                    // File.Replace needs NTFS; fall back to a copy on other volumes.
                    File.Copy(temp, fullPath, true);
                }
            }
            else
            {
                File.Move(temp, fullPath);
            }
        }
        finally
        {
            try
            {
                if (File.Exists(temp)) File.Delete(temp);
            }
            catch (Exception ex) when (ex is IOException || ex is UnauthorizedAccessException)
            {
            }
        }
    }

    public static InventoryData ImportBackupFile(string path)
    {
        var info = new FileInfo(path);
        if (!info.Exists) throw new FileNotFoundException("The backup file does not exist.", path);
        if (info.Length > MaxBackupFileBytes)
            throw new InvalidDataException("The backup file is too large to be a Nias Workshop inventory backup.");
        if (info.Length == 0) throw new InvalidDataException("The backup file is empty.");

        BackupFile? file;
        try
        {
            var json = File.ReadAllText(path, Encoding.UTF8);
            file = Serializer.Deserialize<BackupFile>(json);
        }
        catch (Exception ex)
        {
            throw new InvalidDataException("The selected file is not a readable Nias Workshop backup file.", ex);
        }

        if (file is null ||
            !string.Equals(file.Format, BackupFileFormat, StringComparison.Ordinal) ||
            file.Version != BackupFileVersion ||
            file.Data is null)
            throw new InvalidDataException("The selected file is not a Nias Workshop inventory backup.");

        return Clone(file.Data);
    }

    // Shared NiasWorkshopInventoryBackup document serialization for Google Drive sync.
    // The manual ExportBackupFile path above is unchanged.
    internal static string SerializeBackupJson(InventoryData data, DateTimeOffset exportedAtUtc)
    {
        var file = new BackupFile
        {
            Format = BackupFileFormat,
            Version = BackupFileVersion,
            ExportedAtUtc = GoogleDriveSyncTime.FormatUtc(exportedAtUtc),
            Data = Clone(data)
        };
        return Serializer.Serialize(file);
    }

    internal static BackupDocument ParseBackupJson(string json)
    {
        BackupFile? file;
        try
        {
            file = Serializer.Deserialize<BackupFile>(json);
        }
        catch (Exception ex)
        {
            throw new InvalidDataException("The sync file is not a readable Nias Workshop backup JSON file.", ex);
        }

        if (file is null ||
            !string.Equals(file.Format, BackupFileFormat, StringComparison.Ordinal) ||
            file.Version != BackupFileVersion ||
            file.Data is null)
            throw new InvalidDataException("The sync file is not a Nias Workshop inventory backup.");

        return new BackupDocument
        {
            Format = file.Format,
            Version = file.Version,
            ExportedAtUtc = file.ExportedAtUtc ?? "",
            Data = Clone(file.Data)
        };
    }

    private static DateTime? ParseSavedAtUtc(string? text)
    {
        if (string.IsNullOrWhiteSpace(text)) return null;
        return DateTime.TryParse(text, CultureInfo.InvariantCulture, DateTimeStyles.RoundtripKind, out var parsed)
            ? parsed.ToUniversalTime()
            : null;
    }

    private static void NormalizeInventory(InventoryData data)
    {
        InventoryMigrations.Apply(data);
        if (data.Spools is null) data.Spools = new List<Spool>();
        else data.Spools = data.Spools.Where(s => s is not null).ToList();
        if (data.ResinBottles is null) data.ResinBottles = new List<ResinBottle>();
        else data.ResinBottles = data.ResinBottles.Where(b => b is not null).ToList();
        if (data.Nozzles is null) data.Nozzles = new List<NozzleStock>();
        else data.Nozzles = data.Nozzles.Where(n => n is not null).ToList();
        if (data.ShoppingList is null) data.ShoppingList = new List<ShoppingItem>();
        else data.ShoppingList = data.ShoppingList.Where(s => s is not null).ToList();
        if (data.History is null) data.History = new List<HistoryEvent>();
        else data.History = data.History.Where(h => h is not null).ToList();
        HistoryOperations.Normalize(data.History);
        HistoryOperations.NormalizeTotals(data);
        foreach (var spool in data.Spools)
        {
            spool.PricePerSpool = Math.Max(0m, spool.PricePerSpool);
            SpoolInventory.Normalize(spool);
        }
        foreach (var bottle in data.ResinBottles)
        {
            bottle.PricePerBottle = Math.Max(0m, bottle.PricePerBottle);
            ResinBottleInventory.Normalize(bottle);
        }
        foreach (var nozzle in data.Nozzles)
        {
            nozzle.Quantity = Math.Max(0, nozzle.Quantity);
            nozzle.PricePerUnit = Math.Max(0m, nozzle.PricePerUnit);
        }
        foreach (var item in data.ShoppingList)
        {
            item.Quantity = Math.Max(0, item.Quantity);
            item.PricePerSpool = Math.Max(0m, item.PricePerSpool);
            item.PricePerUnit = Math.Max(0m, item.PricePerUnit);
        }
    }

    public static List<BackupItem> ListBackups()
    {
        var backups = new List<BackupItem>();
        for (var slot = 0; slot < BackupSlotCount; slot++)
        {
            var stored = Read(BackupName(slot));
            if (stored?.Data is null) continue;
            DateTime? savedAt = null;
            if (!string.IsNullOrWhiteSpace(stored.SavedAtUtc) &&
                DateTime.TryParse(stored.SavedAtUtc, CultureInfo.InvariantCulture, DateTimeStyles.RoundtripKind, out var parsed))
                savedAt = parsed;
            backups.Add(new BackupItem { Slot = slot, Generation = stored.Generation, SavedAtUtc = savedAt, Data = stored.Data });
        }
        return backups
            .OrderByDescending(b => b.SavedAtUtc ?? DateTime.MinValue)
            .ThenByDescending(b => b.Generation)
            .ToList();
    }

    public static long Save(InventoryData data)
    {
        NormalizeInventory(data);
        return SaveCore(data, Read(StreamA), Read(StreamB));
    }

    // Save only when the on-disk generation is still the one this window loaded.
    // Prevents two copies of the app from silently overwriting each other.
    public static SaveResult SaveIfUnchanged(InventoryData data, long expectedGeneration)
    {
        NormalizeInventory(data);
        var a = Read(StreamA);
        var b = Read(StreamB);
        var current = new[] { a, b }
            .Where(entry => entry is not null)
            .Select(entry => entry!.Generation)
            .DefaultIfEmpty(0)
            .Max();
        if (current != expectedGeneration)
            return new SaveResult { Generation = current, ConflictGeneration = current };
        return new SaveResult { Generation = SaveCore(data, a, b) };
    }

    private static long SaveCore(InventoryData data, StoredInventory? a, StoredInventory? b)
    {
        var previous = new[] { a, b }.Where(x => x is not null).OrderByDescending(x => x!.Generation).FirstOrDefault();
        if (previous is not null) TryWriteBackup(previous);

        var generation = Math.Max(a?.Generation ?? 0, b?.Generation ?? 0) + 1;
        // Write the older/invalid slot, so an interrupted write leaves the newest slot intact.
        var target = a is null ? StreamA : b is null ? StreamB : a.Generation <= b.Generation ? StreamA : StreamB;
        Write(target, new StoredInventory
        {
            Generation = generation,
            SavedAtUtc = DateTime.UtcNow.ToString("O"),
            Data = data
        });
        return generation;
    }

    private static bool StreamExists(string name)
    {
        try
        {
            using var handle = OpenStream(Executable + name, write: false);
            return !handle.IsInvalid;
        }
        catch (Exception ex) when (ex is IOException || ex is ArgumentException || ex is UnauthorizedAccessException)
        {
            return false;
        }
    }

    private static string BackupName(int slot) => BackupStreamPrefix + slot.ToString(CultureInfo.InvariantCulture);

    private static void TryWriteBackup(StoredInventory previous)
    {
        try
        {
            if (previous.Data is null) return;
            var slots = new StoredInventory?[BackupSlotCount];
            for (var slot = 0; slot < BackupSlotCount; slot++)
                slots[slot] = Read(BackupName(slot));

            var target = Array.FindIndex(slots, item => item is null);
            if (target < 0)
            {
                target = 0;
                for (var slot = 1; slot < BackupSlotCount; slot++)
                    if (slots[slot]!.Generation < slots[target]!.Generation)
                        target = slot;
            }

            Write(BackupName(target), new StoredInventory
            {
                Generation = previous.Generation,
                SavedAtUtc = string.IsNullOrWhiteSpace(previous.SavedAtUtc) ? DateTime.UtcNow.ToString("O") : previous.SavedAtUtc,
                Data = previous.Data
            });
        }
        catch (IOException) { }
        catch (UnauthorizedAccessException) { }
        catch (ArgumentException) { }
    }

    private static void Write(string streamName, StoredInventory value)
    {
        using var handle = OpenStream(Executable + streamName, write: true);
        using var stream = new FileStream(handle, FileAccess.Write);
        var json = Serializer.Serialize(value);
        var bytes = Encoding.UTF8.GetBytes(json);
        stream.Write(bytes, 0, bytes.Length);
        stream.Flush(flushToDisk: true);
    }

    private static StoredInventory? Read(string name)
    {
        try
        {
            using var handle = OpenStream(Executable + name, write: false);
            using var stream = new FileStream(handle, FileAccess.Read);
            using var reader = new StreamReader(stream, Encoding.UTF8);
            return Serializer.Deserialize<StoredInventory>(reader.ReadToEnd());
        }
        catch (FileNotFoundException) { return null; }
        catch (DirectoryNotFoundException) { return null; }
        catch (IOException) { return null; }
        catch (ArgumentException) { return null; }
        catch (InvalidOperationException) { return null; }
    }

    private static SafeFileHandle OpenStream(string path, bool write)
    {
        var handle = CreateFileW(path, write ? 0x40000000u : 0x80000000u, 0x00000001u | 0x00000002u | 0x00000004u,
            IntPtr.Zero, write ? 2u : 3u, 0x00000080u, IntPtr.Zero); // CREATE_ALWAYS / OPEN_EXISTING
        if (handle.IsInvalid)
            throw new IOException($"Could not open EXE data stream (Win32 error {Marshal.GetLastWin32Error()}).");
        return handle;
    }

    [DllImport("kernel32.dll", CharSet = CharSet.Unicode, SetLastError = true, EntryPoint = "CreateFileW")]
    private static extern SafeFileHandle CreateFileW(string fileName, uint desiredAccess, uint shareMode,
        IntPtr securityAttributes, uint creationDisposition, uint flagsAndAttributes, IntPtr templateFile);

    private sealed class StoredInventory
    {
        public long Generation { get; set; }
        public string SavedAtUtc { get; set; } = "";
        public InventoryData Data { get; set; } = new();
    }

    private sealed class BackupFile
    {
        public string Format { get; set; } = "";
        public int Version { get; set; }
        public string ExportedAtUtc { get; set; } = "";
        public InventoryData? Data { get; set; }
    }
}

// Remembers where inventory was last seen so a copied/replaced EXE that lost its
// NTFS alternate data streams can warn instead of silently starting empty.
internal static class InventoryMemory
{
    public static InventoryWarning.RememberedState? Load()
    {
        try
        {
            using var key = Registry.CurrentUser.OpenSubKey(AppRegistry.KeyPath, writable: false);
            if (key is null) return null;
            DateTime? lastBackupExport = null;
            var backupText = key.GetValue("LastBackupExportUtc") as string;
            if (!string.IsNullOrWhiteSpace(backupText) &&
                DateTime.TryParse(backupText, CultureInfo.InvariantCulture, DateTimeStyles.RoundtripKind, out var parsedBackup))
                lastBackupExport = parsedBackup;
            return new InventoryWarning.RememberedState
            {
                LastPath = key.GetValue("LastPath") as string ?? "",
                Generation = ReadLong(key.GetValue("Generation")),
                FilamentCount = ReadInt(key.GetValue("FilamentCount")),
                ResinCount = ReadInt(key.GetValue("ResinCount")),
                NozzleCount = ReadInt(key.GetValue("NozzleCount")),
                ShoppingCount = ReadInt(key.GetValue("ShoppingCount")),
                LastWarningPath = key.GetValue("LastWarningPath") as string ?? "",
                LastBackupExportUtc = lastBackupExport,
                LastBackupExportGeneration = ReadLong(key.GetValue("LastBackupExportGeneration"))
            };
        }
        catch (Exception ex) when (ex is UnauthorizedAccessException || ex is IOException || ex is System.Security.SecurityException || ex is PlatformNotSupportedException)
        {
            return null;
        }
    }

    public static void SaveRemembered(InventoryData data, long generation)
    {
        try
        {
            using var key = Registry.CurrentUser.CreateSubKey(AppRegistry.KeyPath);
            if (key is null) return;
            key.SetValue("LastPath", Application.ExecutablePath, RegistryValueKind.String);
            key.SetValue("Generation", generation, RegistryValueKind.QWord);
            key.SetValue("FilamentCount", data.Spools.Count, RegistryValueKind.DWord);
            key.SetValue("ResinCount", data.ResinBottles.Count, RegistryValueKind.DWord);
            key.SetValue("NozzleCount", data.Nozzles.Count, RegistryValueKind.DWord);
            key.SetValue("ShoppingCount", data.ShoppingList.Count, RegistryValueKind.DWord);
            key.DeleteValue("LastWarningPath", throwOnMissingValue: false);
        }
        catch (Exception ex) when (ex is UnauthorizedAccessException || ex is IOException || ex is System.Security.SecurityException || ex is PlatformNotSupportedException)
        {
        }
    }

    public static void SaveWarningShown(string path)
    {
        try
        {
            using var key = Registry.CurrentUser.CreateSubKey(AppRegistry.KeyPath);
            key?.SetValue("LastWarningPath", path, RegistryValueKind.String);
        }
        catch (Exception ex) when (ex is UnauthorizedAccessException || ex is IOException || ex is System.Security.SecurityException || ex is PlatformNotSupportedException)
        {
        }
    }

    public static void SaveBackupExport(DateTime utc, long generation)
    {
        try
        {
            using var key = Registry.CurrentUser.CreateSubKey(AppRegistry.KeyPath);
            if (key is null) return;
            key.SetValue("LastBackupExportUtc", utc.ToUniversalTime().ToString("O"), RegistryValueKind.String);
            key.SetValue("LastBackupExportGeneration", generation, RegistryValueKind.QWord);
        }
        catch (Exception ex) when (ex is UnauthorizedAccessException || ex is IOException || ex is System.Security.SecurityException || ex is PlatformNotSupportedException)
        {
        }
    }

    private static long ReadLong(object? value)
    {
        try { return value is null ? 0 : Convert.ToInt64(value, CultureInfo.InvariantCulture); }
        catch (Exception) { return 0; }
    }

    private static int ReadInt(object? value)
    {
        try { return value is null ? 0 : Convert.ToInt32(value, CultureInfo.InvariantCulture); }
        catch (Exception) { return 0; }
    }
}

internal static class InventoryWarning
{
    internal sealed class RememberedState
    {
        public string LastPath { get; set; } = "";
        public long Generation { get; set; }
        public int FilamentCount { get; set; }
        public int ResinCount { get; set; }
        public int NozzleCount { get; set; }
        public int ShoppingCount { get; set; }
        public string LastWarningPath { get; set; } = "";
        public DateTime? LastBackupExportUtc { get; set; }
        public long LastBackupExportGeneration { get; set; }
    }

    public static bool ShouldWarn(bool hasInventoryStreams, InventoryData data, string currentPath, RememberedState? remembered)
    {
        if (hasInventoryStreams) return false;
        if (data.Spools.Count > 0 || data.ResinBottles.Count > 0 || data.Nozzles.Count > 0 || data.ShoppingList.Count > 0) return false;
        if (remembered is null) return false;
        var rememberedItems = remembered.FilamentCount + remembered.ResinCount + remembered.NozzleCount + remembered.ShoppingCount;
        if (rememberedItems <= 0 || string.IsNullOrWhiteSpace(remembered.LastPath)) return false;
        if (string.Equals(remembered.LastWarningPath, currentPath, StringComparison.OrdinalIgnoreCase)) return false;
        return true;
    }
}
