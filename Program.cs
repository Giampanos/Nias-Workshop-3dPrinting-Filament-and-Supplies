using System;
using System.Collections.Generic;
using System.Globalization;
using System.IO;
using System.Linq;
using System.Reflection;
using System.Runtime.InteropServices;
using System.Text;
using System.Web.Script.Serialization;
using System.Windows.Forms;
using Microsoft.Win32;
using Microsoft.Win32.SafeHandles;

[assembly: AssemblyTitle("Nias Workshop 3D Printing Filament & Supplies")]
[assembly: AssemblyDescription("3D printing filament, nozzle and shopping inventory")]
[assembly: AssemblyCompany("Nias Workshop")]
[assembly: AssemblyProduct("NiasWorkshop")]
[assembly: AssemblyVersion("1.0.0.0")]
[assembly: AssemblyFileVersion("1.0.0.0")]

namespace NiasWorkshop;

internal static class Program
{
    [STAThread]
    private static void Main()
    {
        Application.EnableVisualStyles();
        Application.SetCompatibleTextRenderingDefault(false);
        Application.Run(new MainForm());
    }
}

public sealed class InventoryData
{
    public List<Spool> Spools { get; set; } = [];
    public List<NozzleStock> Nozzles { get; set; } = [];
    public List<ShoppingItem> ShoppingList { get; set; } = [];
}

public sealed class ShoppingItem
{
    public Guid Id { get; set; } = Guid.NewGuid();
    public string Name { get; set; } = "";
    public string Category { get; set; } = "Filament";
    public string Brand { get; set; } = "";
    public string Type { get; set; } = "";
    public string Color { get; set; } = "";
    public string Diameter { get; set; } = "";
    public string Material { get; set; } = "";
    public int SpoolWeightGrams { get; set; } = 1000;
    public int Quantity { get; set; } = 1;
    public decimal PricePerSpool { get; set; }
    public decimal PricePerUnit { get; set; }
    public string Unit { get; set; } = "pcs";
    public string Notes { get; set; } = "";
    public string AddedAt { get; set; } = "";
}

public sealed class Spool
{
    public Guid Id { get; set; } = Guid.NewGuid();
    public string Brand { get; set; } = "";
    public string Type { get; set; } = "";
    public string Color { get; set; } = "";
    public string Diameter { get; set; } = "1.75 mm";
    public int SpoolWeightGrams { get; set; } = 1000;
    public int Quantity { get; set; } = 1;
    public int RemainingGrams { get; set; } = 1000;
    public List<int> SpoolRemainings { get; set; } = new();
    public decimal PricePerSpool { get; set; }
    public string Notes { get; set; } = "";
    public string AddedAt { get; set; } = "";
}

public sealed class NozzleStock
{
    public Guid Id { get; set; } = Guid.NewGuid();
    public string PrinterBrand { get; set; } = "";
    public string System { get; set; } = "";
    public string Diameter { get; set; } = "0.4 mm";
    public string Material { get; set; } = "Brass";
    public int Quantity { get; set; } = 1;
    public decimal PricePerUnit { get; set; }
    public string Notes { get; set; } = "";
    public string AddedAt { get; set; } = "";
}

// Tracks one remaining-grams value per physical spool while keeping Quantity and
// RemainingGrams synchronized for legacy data and older backups.
internal static class SpoolInventory
{
    public static void Normalize(Spool spool)
    {
        if (spool.SpoolRemainings is null) spool.SpoolRemainings = new List<int>();
        var weight = spool.SpoolWeightGrams > 0 ? spool.SpoolWeightGrams : 1000;
        if (spool.SpoolRemainings.Count == 0)
        {
            if (spool.Quantity > 0)
            {
                var remaining = Math.Max(0, spool.RemainingGrams);
                for (var i = 0; i < spool.Quantity; i++) spool.SpoolRemainings.Add(remaining);
            }
        }
        else if (spool.Quantity > spool.SpoolRemainings.Count)
        {
            for (var i = spool.SpoolRemainings.Count; i < spool.Quantity; i++) spool.SpoolRemainings.Add(weight);
        }
        else if (spool.Quantity < spool.SpoolRemainings.Count)
        {
            if (spool.Quantity <= 0) spool.SpoolRemainings.Clear();
            else spool.SpoolRemainings.RemoveRange(spool.Quantity, spool.SpoolRemainings.Count - spool.Quantity);
        }
        Sync(spool);
    }

    public static void Sync(Spool spool)
    {
        if (spool.SpoolRemainings is null) spool.SpoolRemainings = new List<int>();
        spool.SpoolRemainings = spool.SpoolRemainings.Select(r => Math.Max(0, r)).OrderBy(r => r).ToList();
        spool.Quantity = spool.SpoolRemainings.Count;
        spool.RemainingGrams = spool.SpoolRemainings.Count > 0 ? spool.SpoolRemainings[0] : 0;
    }

    public static void SetQuantity(Spool spool, int quantity)
    {
        Normalize(spool);
        quantity = Math.Max(0, quantity);
        var weight = spool.SpoolWeightGrams > 0 ? spool.SpoolWeightGrams : 1000;
        if (quantity > spool.SpoolRemainings.Count)
        {
            for (var i = spool.SpoolRemainings.Count; i < quantity; i++) spool.SpoolRemainings.Add(weight);
        }
        else if (quantity < spool.SpoolRemainings.Count)
        {
            if (quantity <= 0) spool.SpoolRemainings.Clear();
            else spool.SpoolRemainings.RemoveRange(quantity, spool.SpoolRemainings.Count - quantity);
        }
        Sync(spool);
    }

    public static void Consume(Spool spool, int spoolIndex, int grams)
    {
        Normalize(spool);
        if (spool.SpoolRemainings.Count == 0 || grams <= 0) return;
        if (spoolIndex < 0 || spoolIndex >= spool.SpoolRemainings.Count) spoolIndex = 0;
        spool.SpoolRemainings[spoolIndex] = Math.Max(0, spool.SpoolRemainings[spoolIndex] - grams);
        Sync(spool);
    }

    public static bool FinishOpen(Spool spool)
    {
        Normalize(spool);
        if (spool.SpoolRemainings.Count == 0) return false;
        spool.SpoolRemainings.RemoveAt(0);
        Sync(spool);
        return true;
    }

    public static void ApplyEdit(Spool spool, int quantity, int remainingInputGrams, int spoolWeightGrams)
    {
        Normalize(spool);
        var oldList = spool.SpoolRemainings.ToList();
        var oldActive = oldList.Count > 0 ? oldList[0] : 0;
        var weight = spoolWeightGrams > 0 ? spoolWeightGrams : 1000;
        var active = Math.Max(0, Math.Min(remainingInputGrams, weight));
        quantity = Math.Max(0, quantity);
        List<int> result;
        if (oldList.Count == 0)
        {
            result = Enumerable.Repeat(active, quantity).ToList();
        }
        else
        {
            result = oldList.Select(r => Math.Min(Math.Max(0, r), weight)).ToList();
            if (remainingInputGrams != oldActive) result[0] = active;
            if (quantity > result.Count)
            {
                for (var i = result.Count; i < quantity; i++) result.Add(weight);
            }
            else if (quantity < result.Count)
            {
                if (quantity <= 0) result.Clear();
                else result.RemoveRange(quantity, result.Count - quantity);
            }
        }
        spool.SpoolWeightGrams = weight;
        spool.SpoolRemainings = result;
        Sync(spool);
    }
}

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
        public bool HasInventoryStreams { get; set; }
    }

    public static LoadResult LoadWithStatus()
    {
        var candidates = new[] { Read(StreamA), Read(StreamB) }.Where(x => x is not null).OrderByDescending(x => x!.Generation).ToList();
        var newest = candidates.FirstOrDefault();
        var data = newest?.Data ?? new InventoryData();
        NormalizeInventory(data);
        return new LoadResult
        {
            Data = data,
            Generation = newest?.Generation ?? 0,
            HasInventoryStreams = newest is not null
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
        File.WriteAllText(path, json, new UTF8Encoding(encoderShouldEmitUTF8Identifier: false));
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

    private static void NormalizeInventory(InventoryData data)
    {
        if (data.Spools is null) data.Spools = new List<Spool>();
        else data.Spools = data.Spools.Where(s => s is not null).ToList();
        if (data.Nozzles is null) data.Nozzles = new List<NozzleStock>();
        else data.Nozzles = data.Nozzles.Where(n => n is not null).ToList();
        if (data.ShoppingList is null) data.ShoppingList = new List<ShoppingItem>();
        else data.ShoppingList = data.ShoppingList.Where(s => s is not null).ToList();
        foreach (var spool in data.Spools)
        {
            spool.PricePerSpool = Math.Max(0m, spool.PricePerSpool);
            SpoolInventory.Normalize(spool);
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

    public static void Save(InventoryData data)
    {
        var a = Read(StreamA);
        var b = Read(StreamB);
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
    private const string KeyPath = @"Software\NiasWorkshop";

    public static InventoryWarning.RememberedState? Load()
    {
        try
        {
            using var key = Registry.CurrentUser.OpenSubKey(KeyPath, writable: false);
            if (key is null) return null;
            return new InventoryWarning.RememberedState
            {
                LastPath = key.GetValue("LastPath") as string ?? "",
                Generation = ReadLong(key.GetValue("Generation")),
                FilamentCount = ReadInt(key.GetValue("FilamentCount")),
                NozzleCount = ReadInt(key.GetValue("NozzleCount")),
                ShoppingCount = ReadInt(key.GetValue("ShoppingCount")),
                LastWarningPath = key.GetValue("LastWarningPath") as string ?? ""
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
            using var key = Registry.CurrentUser.CreateSubKey(KeyPath);
            if (key is null) return;
            key.SetValue("LastPath", Application.ExecutablePath, RegistryValueKind.String);
            key.SetValue("Generation", generation, RegistryValueKind.QWord);
            key.SetValue("FilamentCount", data.Spools.Count, RegistryValueKind.DWord);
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
            using var key = Registry.CurrentUser.CreateSubKey(KeyPath);
            key?.SetValue("LastWarningPath", path, RegistryValueKind.String);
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
        public int NozzleCount { get; set; }
        public int ShoppingCount { get; set; }
        public string LastWarningPath { get; set; } = "";
    }

    public static bool ShouldWarn(bool hasInventoryStreams, InventoryData data, string currentPath, RememberedState? remembered)
    {
        if (hasInventoryStreams) return false;
        if (data.Spools.Count > 0 || data.Nozzles.Count > 0 || data.ShoppingList.Count > 0) return false;
        if (remembered is null) return false;
        var rememberedItems = remembered.FilamentCount + remembered.NozzleCount + remembered.ShoppingCount;
        if (rememberedItems <= 0 || string.IsNullOrWhiteSpace(remembered.LastPath)) return false;
        if (string.Equals(remembered.LastWarningPath, currentPath, StringComparison.OrdinalIgnoreCase)) return false;
        return true;
    }
}

internal static class ReferenceCatalog
{
    public static readonly string[] FilamentBrands =
    [
        "3D-Fuel", "3DXTECH", "Anycubic", "Atomic", "AzureFilm", "Bambu Lab", "Creality",
        "Elegoo", "eSUN", "Fiberlogy", "Flashforge", "FormFutura", "Hatchbox", "Inland",
        "MatterHackers", "NinjaTek", "Overture", "Polymaker", "Prusament", "Raise3D",
        "Spectrum", "SUNLU", "colorFabb", "Other"
    ];

    public static readonly string[] FilamentTypes =
    [
        "PLA", "PLA+", "PLA High Speed", "PLA Matte", "PLA Silk", "PLA Tough", "PLA-CF",
        "PLA-GF", "PLA Wood", "PLA Marble", "PLA Glow", "PLA Metal-filled", "PLA Lightweight",
        "PETG", "PETG-CF", "PETG-GF", "PETG-ESD", "PCTG", "PET", "PET-CF", "ABS", "ABS+",
        "ABS-CF", "ABS-GF", "ASA", "ASA-CF", "ASA-GF", "TPU", "TPE", "TPC", "PEBA",
        "PA6 / Nylon", "PA11", "PA12", "PA-CF", "PA-GF", "PAHT-CF", "PC", "PC-ABS",
        "PP", "PVA", "BVOH", "HIPS", "PVB", "CPE", "PPS", "PPS-CF", "PEEK", "PEKK",
        "PEI / ULTEM", "PVDF", "Support material", "Other"
    ];

    private static readonly string[] BambuTypes =
    [
        "PLA Basic", "PLA Matte", "PLA Lite", "PLA Pure", "PLA Tough+", "PLA Silk+",
        "PLA Silk Dual Color", "PLA Metal", "PLA Sparkle", "PLA Galaxy", "PLA Wood",
        "PLA Marble", "PLA Translucent", "PLA Glow", "PLA Aero", "PLA Basic Gradient",
        "PLA-CF", "PETG Basic", "PETG HF", "PETG Matte", "PETG Translucent", "PETG-CF",
        "ABS", "ABS-GF", "ASA", "ASA-CF", "PC", "PC-FR", "TPU 95A HF", "TPU 90A",
        "TPU 85A", "PA6-CF", "PA6-GF", "PAHT-CF", "PPA-CF", "PPS-CF", "PVA",
        "Support for PLA", "Support for PLA/PETG", "Support for ABS", "Other"
    ];

    private static readonly string[] CommonColors =
    [
        "Black", "White", "Gray", "Silver", "Red", "Orange", "Yellow", "Green", "Blue",
        "Navy", "Purple", "Pink", "Brown", "Beige", "Clear", "Natural", "Gold", "Copper",
        "Rainbow", "Other / custom"
    ];

    private static readonly string[] BambuColors =
    [
        "Jade White", "Beige", "Light Gray", "Silver", "Gray", "Dark Gray", "Black",
        "Magenta", "Pink", "Hot Pink", "Orange", "Pumpkin Orange", "Gold",
        "Sunflower Yellow", "Yellow", "Bronze", "Bright Green", "Bambu Green",
        "Mistletoe Green", "Turquoise", "Cyan", "Blue", "Cobalt Blue", "Blue Grey",
        "Purple", "Indigo Purple", "Cocoa Brown", "Brown", "Maroon Red", "Red",
        "Baby Blue", "Avocado Green", "Lime", "Other / custom"
    ];

    private static readonly string[] SunluColors =
    [
        "Grey", "White", "Black", "Red", "Yellow", "Green", "Cyan", "Beige", "Ceramic",
        "Bone White", "Oak", "Vivid Yellow", "Coffee Brown", "Magenta", "Roasted Chestnut",
        "Olive Green", "Sunny Orange", "Midnight", "Klein Blue", "Lavender Purple", "Other / custom"
    ];

    private static readonly string[] EsunColors =
    [
        "Almond Yellow", "Apricot", "Aqua", "Baby Blue", "Baby Pink", "Beige", "Black",
        "Blue", "Bone White", "Brown", "Cold White", "Coral Orange", "Cyan", "Dark Blue",
        "Fire Engine Red", "Gold", "Grass Green", "Green", "Grey", "Haze Blue",
        "Holly Green", "Jade Green", "Light Beige", "Light Blue", "Light Brown",
        "Light Khaki", "Lilac", "Magenta", "Matcha Green", "Milky White", "Mint Green",
        "Mustard Green", "Olive Green", "Orange", "Peach Pink", "Peak Green", "Pine Green",
        "Pink", "Purple", "Red", "RGB Blue", "RGB Green", "RGB Red", "Silver",
        "Soft Blue", "Soft Pink", "Space Blue", "Very Peri", "White", "Yellow", "Other / custom"
    ];

    public static string[] TypesForBrand(string brand) =>
        brand.Equals("Bambu Lab", StringComparison.OrdinalIgnoreCase) ? BambuTypes : FilamentTypes;

    public static string DefaultTypeForBrand(string brand) =>
        brand.Equals("Bambu Lab", StringComparison.OrdinalIgnoreCase) ? "PLA Basic" : "PLA";

    public static string[] ColorsForBrand(string brand) => brand.ToLowerInvariant() switch
    {
        "bambu lab" => BambuColors,
        "sunlu" => SunluColors,
        "esun" => EsunColors,
        "polymaker" => ["Black", "White", "Gray", "Red", "Orange", "Yellow", "Green", "Blue", "Purple", "Teal", "Brown", "Army Beige", "Army Green", "Other / custom"],
        _ => CommonColors
    };

    public static readonly string[] NozzleSystems =
    [
        "MK8", "MK10", "E3D V6", "Volcano", "E3D Revo", "Prusa Nextruder",
        "Bambu Lab X1/P1", "Bambu Lab A1", "Bambu Lab H2/P2/X2", "Bambu Lab H3/P3",
        "Creality Unicorn", "Creality K1", "Other / custom"
    ];

    public static readonly string[] NozzleDiameters =
        ["0.15 mm", "0.2 mm", "0.25 mm", "0.3 mm", "0.4 mm", "0.5 mm", "0.6 mm", "0.8 mm", "1.0 mm", "1.2 mm", "1.4 mm"];
    public static readonly string[] NozzleMaterials =
        ["Brass", "Plated copper", "Stainless steel", "Hardened steel", "Tungsten carbide", "Ruby / abrasive tip", "Other"];
}
