using System;
using System.Collections.Generic;
using System.Drawing;
using System.Globalization;
using System.Linq;
using System.Windows.Forms;
using System.Web.Script.Serialization;
using Microsoft.Win32;

namespace NiasWorkshop;

internal static class AppRegistry
{
    public const string KeyPath = @"Software\NiasWorkshop";
}

public sealed class LowStockSettings
{
    public int FilamentQuantityThreshold { get; set; } = 1;
    public int FilamentRemainingPercent { get; set; } = 20;
    public int ResinQuantityThreshold { get; set; } = 1;
    public int ResinRemainingPercent { get; set; } = 20;
    public int NozzleQuantityThreshold { get; set; } = 1;

    public LowStockSettings Clone() => new()
    {
        FilamentQuantityThreshold = FilamentQuantityThreshold,
        FilamentRemainingPercent = FilamentRemainingPercent,
        ResinQuantityThreshold = ResinQuantityThreshold,
        ResinRemainingPercent = ResinRemainingPercent,
        NozzleQuantityThreshold = NozzleQuantityThreshold
    };

    public void Normalize()
    {
        FilamentQuantityThreshold = Math.Min(100000, Math.Max(0, FilamentQuantityThreshold));
        FilamentRemainingPercent = Math.Min(100, Math.Max(1, FilamentRemainingPercent));
        ResinQuantityThreshold = Math.Min(100000, Math.Max(0, ResinQuantityThreshold));
        ResinRemainingPercent = Math.Min(100, Math.Max(1, ResinRemainingPercent));
        NozzleQuantityThreshold = Math.Min(100000, Math.Max(0, NozzleQuantityThreshold));
    }

    public bool IsLowStock(Spool spool)
    {
        if (spool.Quantity <= 0) return false;
        if (spool.Quantity <= FilamentQuantityThreshold) return true;
        var totalRemaining = spool.SpoolRemainings is { Count: > 0 }
            ? spool.SpoolRemainings.Sum(r => (long)Math.Max(0, r))
            : Math.Max(0, spool.RemainingGrams);
        return spool.SpoolWeightGrams > 0 &&
               totalRemaining <= spool.SpoolWeightGrams * (FilamentRemainingPercent / 100.0);
    }

    public bool IsLowStock(ResinBottle bottle)
    {
        if (bottle.Quantity <= 0) return false;
        if (bottle.Quantity <= ResinQuantityThreshold) return true;
        var totalRemaining = bottle.BottleRemainings is { Count: > 0 }
            ? bottle.BottleRemainings.Sum(r => (long)Math.Max(0, r))
            : Math.Max(0, bottle.RemainingGrams);
        return bottle.BottleWeightGrams > 0 &&
               totalRemaining <= bottle.BottleWeightGrams * (ResinRemainingPercent / 100.0);
    }

    public bool IsLowStock(NozzleStock nozzle) =>
        nozzle.Quantity > 0 && nozzle.Quantity <= NozzleQuantityThreshold;
}

public sealed class GoogleDriveSyncSettings
{
    public bool Enabled { get; set; }
    public bool AutoSync { get; set; } = true;
    public string SyncFilePath { get; set; } = "";
    public DateTimeOffset? LastSyncedUtc { get; set; }

    public GoogleDriveSyncSettings Clone() => new()
    {
        Enabled = Enabled,
        AutoSync = AutoSync,
        SyncFilePath = SyncFilePath,
        LastSyncedUtc = LastSyncedUtc
    };
}

internal static class SettingsStore
{
    public static LowStockSettings LoadLowStock()
    {
        var settings = new LowStockSettings();
        try
        {
            using var key = Registry.CurrentUser.OpenSubKey(AppRegistry.KeyPath, writable: false);
            if (key is not null)
            {
                settings.FilamentQuantityThreshold = ReadInt(key.GetValue("LowStockFilamentQuantity"), settings.FilamentQuantityThreshold);
                settings.FilamentRemainingPercent = ReadInt(key.GetValue("LowStockFilamentRemainingPercent"), settings.FilamentRemainingPercent);
                settings.ResinQuantityThreshold = ReadInt(key.GetValue("LowStockResinQuantity"), settings.ResinQuantityThreshold);
                settings.ResinRemainingPercent = ReadInt(key.GetValue("LowStockResinRemainingPercent"), settings.ResinRemainingPercent);
                settings.NozzleQuantityThreshold = ReadInt(key.GetValue("LowStockNozzleQuantity"), settings.NozzleQuantityThreshold);
            }
        }
        catch (Exception ex) when (ex is UnauthorizedAccessException || ex is System.IO.IOException || ex is System.Security.SecurityException || ex is PlatformNotSupportedException)
        {
        }
        settings.Normalize();
        return settings;
    }

    public static void SaveLowStock(LowStockSettings settings)
    {
        var normalized = settings.Clone();
        normalized.Normalize();
        try
        {
            using var key = Registry.CurrentUser.CreateSubKey(AppRegistry.KeyPath);
            if (key is null) return;
            key.SetValue("LowStockFilamentQuantity", normalized.FilamentQuantityThreshold, RegistryValueKind.DWord);
            key.SetValue("LowStockFilamentRemainingPercent", normalized.FilamentRemainingPercent, RegistryValueKind.DWord);
            key.SetValue("LowStockResinQuantity", normalized.ResinQuantityThreshold, RegistryValueKind.DWord);
            key.SetValue("LowStockResinRemainingPercent", normalized.ResinRemainingPercent, RegistryValueKind.DWord);
            key.SetValue("LowStockNozzleQuantity", normalized.NozzleQuantityThreshold, RegistryValueKind.DWord);
        }
        catch (Exception ex) when (ex is UnauthorizedAccessException || ex is System.IO.IOException || ex is System.Security.SecurityException || ex is PlatformNotSupportedException)
        {
        }
    }

    public static bool LoadCheckForUpdates()
    {
        try
        {
            using var key = Registry.CurrentUser.OpenSubKey(AppRegistry.KeyPath, writable: false);
            var value = key?.GetValue("CheckForUpdates");
            if (value is not null)
                return ReadInt(value, 1) != 0;
        }
        catch (Exception ex) when (ex is UnauthorizedAccessException || ex is System.IO.IOException || ex is System.Security.SecurityException || ex is PlatformNotSupportedException)
        {
        }
        return true;
    }

    public static void SaveCheckForUpdates(bool enabled)
    {
        try
        {
            using var key = Registry.CurrentUser.CreateSubKey(AppRegistry.KeyPath);
            key?.SetValue("CheckForUpdates", enabled ? 1 : 0, RegistryValueKind.DWord);
        }
        catch (Exception ex) when (ex is UnauthorizedAccessException || ex is System.IO.IOException || ex is System.Security.SecurityException || ex is PlatformNotSupportedException)
        {
        }
    }

    public static GoogleDriveSyncSettings LoadGoogleDriveSync()
    {
        var settings = new GoogleDriveSyncSettings();
        try
        {
            using var key = Registry.CurrentUser.OpenSubKey(AppRegistry.KeyPath, writable: false);
            if (key is not null)
            {
                settings.Enabled = ReadInt(key.GetValue("GoogleDriveSyncEnabled"), 0) != 0;
                settings.AutoSync = ReadInt(key.GetValue("GoogleDriveAutoSync"), 1) != 0;
                settings.SyncFilePath = (key.GetValue("GoogleDriveSyncFilePath") as string ?? "").Trim();
                if (GoogleDriveSyncTime.TryParseUtc(key.GetValue("GoogleDriveLastSyncedUtc") as string, out var lastSynced))
                    settings.LastSyncedUtc = lastSynced;
            }
        }
        catch (Exception ex) when (ex is UnauthorizedAccessException || ex is System.IO.IOException || ex is System.Security.SecurityException || ex is PlatformNotSupportedException)
        {
        }
        if (settings.SyncFilePath.Length == 0) settings.SyncFilePath = "";
        return settings;
    }

    public static void SaveGoogleDriveSync(GoogleDriveSyncSettings settings)
    {
        try
        {
            using var key = Registry.CurrentUser.CreateSubKey(AppRegistry.KeyPath);
            if (key is null) return;
            key.SetValue("GoogleDriveSyncEnabled", settings.Enabled ? 1 : 0, RegistryValueKind.DWord);
            key.SetValue("GoogleDriveAutoSync", settings.AutoSync ? 1 : 0, RegistryValueKind.DWord);
            key.SetValue("GoogleDriveSyncFilePath", settings.SyncFilePath ?? "", RegistryValueKind.String);
            if (settings.LastSyncedUtc.HasValue)
                key.SetValue("GoogleDriveLastSyncedUtc", GoogleDriveSyncTime.FormatUtc(settings.LastSyncedUtc.Value), RegistryValueKind.String);
            else
                key.DeleteValue("GoogleDriveLastSyncedUtc", throwOnMissingValue: false);
        }
        catch (Exception ex) when (ex is UnauthorizedAccessException || ex is System.IO.IOException || ex is System.Security.SecurityException || ex is PlatformNotSupportedException)
        {
        }
    }

    public static void ClearGoogleDriveSync()
    {
        try
        {
            using var key = Registry.CurrentUser.OpenSubKey(AppRegistry.KeyPath, writable: true);
            if (key is null) return;
            key.DeleteValue("GoogleDriveSyncEnabled", throwOnMissingValue: false);
            key.DeleteValue("GoogleDriveAutoSync", throwOnMissingValue: false);
            key.DeleteValue("GoogleDriveSyncFilePath", throwOnMissingValue: false);
            key.DeleteValue("GoogleDriveLastSyncedUtc", throwOnMissingValue: false);
        }
        catch (Exception ex) when (ex is UnauthorizedAccessException || ex is System.IO.IOException || ex is System.Security.SecurityException || ex is PlatformNotSupportedException)
        {
        }
    }

    private static int ReadInt(object? value, int fallback)
    {
        try { return value is null ? fallback : Convert.ToInt32(value, System.Globalization.CultureInfo.InvariantCulture); }
        catch (Exception) { return fallback; }
    }
}

internal sealed class WindowPlacement
{
    public Rectangle Bounds { get; set; }
    public bool Maximized { get; set; }
}

internal static class WindowPlacementStore
{
    public static WindowPlacement? Load()
    {
        try
        {
            using var key = Registry.CurrentUser.OpenSubKey(AppRegistry.KeyPath, writable: false);
            if (key is null) return null;
            var x = ReadLong(key.GetValue("WindowX"), long.MinValue);
            var y = ReadLong(key.GetValue("WindowY"), long.MinValue);
            var width = ReadLong(key.GetValue("WindowWidth"), 0);
            var height = ReadLong(key.GetValue("WindowHeight"), 0);
            if (x == long.MinValue || y == long.MinValue || width < 900 || height < 600 ||
                width > 100000 || height > 100000)
                return null;
            var bounds = new Rectangle((int)x, (int)y, (int)width, (int)height);
            if (!IsVisibleOnAnyScreen(bounds)) return null;
            var bestArea = Screen.AllScreens
                .OrderByDescending(screen => Rectangle.Intersect(bounds, screen.WorkingArea).Width * (long)Rectangle.Intersect(bounds, screen.WorkingArea).Height)
                .First()
                .WorkingArea;
            return new WindowPlacement
            {
                Bounds = ClampToWorkingArea(bounds, bestArea),
                Maximized = ReadLong(key.GetValue("WindowMaximized"), 0) != 0
            };
        }
        catch (Exception ex) when (ex is UnauthorizedAccessException || ex is System.IO.IOException || ex is System.Security.SecurityException || ex is PlatformNotSupportedException)
        {
            return null;
        }
    }

    public static void Save(Form form)
    {
        try
        {
            var bounds = form.WindowState == FormWindowState.Normal ? form.Bounds : form.RestoreBounds;
            if (bounds.Width < 900 || bounds.Height < 600) return;
            using var key = Registry.CurrentUser.CreateSubKey(AppRegistry.KeyPath);
            if (key is null) return;
            key.SetValue("WindowX", bounds.X.ToString(CultureInfo.InvariantCulture), RegistryValueKind.String);
            key.SetValue("WindowY", bounds.Y.ToString(CultureInfo.InvariantCulture), RegistryValueKind.String);
            key.SetValue("WindowWidth", bounds.Width.ToString(CultureInfo.InvariantCulture), RegistryValueKind.String);
            key.SetValue("WindowHeight", bounds.Height.ToString(CultureInfo.InvariantCulture), RegistryValueKind.String);
            key.SetValue("WindowMaximized", form.WindowState == FormWindowState.Maximized ? 1 : 0, RegistryValueKind.DWord);
        }
        catch (Exception ex) when (ex is UnauthorizedAccessException || ex is System.IO.IOException || ex is System.Security.SecurityException || ex is PlatformNotSupportedException)
        {
        }
    }

    internal static Rectangle ClampToWorkingArea(Rectangle bounds, Rectangle workingArea)
    {
        var width = Math.Min(bounds.Width, workingArea.Width);
        var height = Math.Min(bounds.Height, workingArea.Height);
        var x = Math.Min(Math.Max(bounds.Left, workingArea.Left), workingArea.Right - width);
        var y = Math.Min(Math.Max(bounds.Top, workingArea.Top), workingArea.Bottom - height);
        return new Rectangle(x, y, width, height);
    }

    private static bool IsVisibleOnAnyScreen(Rectangle bounds)
    {
        foreach (var screen in Screen.AllScreens)
        {
            var visible = Rectangle.Intersect(bounds, screen.WorkingArea);
            if (visible.Width >= 120 && visible.Height >= 80) return true;
        }
        return false;
    }

    private static long ReadLong(object? value, long fallback)
    {
        if (value is null) return fallback;
        return long.TryParse(Convert.ToString(value, CultureInfo.InvariantCulture), NumberStyles.Integer, CultureInfo.InvariantCulture, out var parsed)
            ? parsed
            : fallback;
    }
}

public sealed class TabViewState
{
    public string Search { get; set; } = "";
    public int SortIndex { get; set; }
    public int ViewIndex { get; set; }
}

// Per-tab search/sort/view state, remembered between launches.
internal static class ViewStateStore
{
    private static readonly JavaScriptSerializer Serializer = new() { MaxJsonLength = 1_000_000 };

    public static Dictionary<string, TabViewState> Load()
    {
        try
        {
            using var key = Registry.CurrentUser.OpenSubKey(AppRegistry.KeyPath, writable: false);
            return Deserialize(key?.GetValue("ViewStates") as string);
        }
        catch (Exception ex) when (ex is UnauthorizedAccessException || ex is System.IO.IOException || ex is System.Security.SecurityException || ex is PlatformNotSupportedException)
        {
            return new Dictionary<string, TabViewState>(StringComparer.OrdinalIgnoreCase);
        }
    }

    public static void Save(Dictionary<string, TabViewState> states)
    {
        try
        {
            using var key = Registry.CurrentUser.CreateSubKey(AppRegistry.KeyPath);
            key?.SetValue("ViewStates", Serialize(states), RegistryValueKind.String);
        }
        catch (Exception ex) when (ex is UnauthorizedAccessException || ex is System.IO.IOException || ex is System.Security.SecurityException || ex is PlatformNotSupportedException)
        {
        }
    }

    internal static string Serialize(Dictionary<string, TabViewState> states) =>
        Serializer.Serialize(states);

    internal static Dictionary<string, TabViewState> Deserialize(string? json)
    {
        var result = new Dictionary<string, TabViewState>(StringComparer.OrdinalIgnoreCase);
        if (string.IsNullOrWhiteSpace(json)) return result;
        try
        {
            var parsed = Serializer.Deserialize<Dictionary<string, TabViewState>>(json);
            if (parsed is null) return result;
            foreach (var pair in parsed)
            {
                if (string.IsNullOrWhiteSpace(pair.Key) || pair.Value is null) continue;
                Sanitize(pair.Value);
                result[pair.Key] = pair.Value;
            }
        }
        catch (Exception ex) when (ex is ArgumentException || ex is InvalidOperationException || ex is FormatException)
        {
        }
        return result;
    }

    internal static TabViewState Sanitize(TabViewState state)
    {
        state.Search = (state.Search ?? "").Trim();
        state.SortIndex = Math.Min(4, Math.Max(0, state.SortIndex));
        state.ViewIndex = Math.Min(2, Math.Max(0, state.ViewIndex));
        return state;
    }
}

internal static class BackupReminder
{
    public const int ReminderDays = 14;
    public const int ReminderChanges = 40;
    public const int FirstExportGeneration = 20;

    public static bool ShouldRemind(DateTime? lastExportUtc, long lastExportGeneration, long currentGeneration, int itemCount, DateTime nowUtc)
    {
        if (itemCount <= 0 || currentGeneration <= 0) return false;
        if (lastExportUtc is null) return currentGeneration >= FirstExportGeneration;
        if ((nowUtc.ToUniversalTime() - lastExportUtc.Value.ToUniversalTime()).TotalDays >= ReminderDays) return true;
        return currentGeneration - lastExportGeneration >= ReminderChanges;
    }

    public static string Describe(DateTime? lastExportUtc, DateTime nowUtc)
    {
        if (lastExportUtc is null)
            return "No manual backup export recorded yet.";
        var days = Math.Max(0, (int)(nowUtc.ToUniversalTime() - lastExportUtc.Value.ToUniversalTime()).TotalDays);
        return days == 0
            ? "Last backup export: today."
            : $"Last backup export: {days} day{(days == 1 ? "" : "s")} ago ({lastExportUtc.Value.ToLocalTime():yyyy-MM-dd}).";
    }
}
