using System;
using System.Linq;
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
    public int NozzleQuantityThreshold { get; set; } = 1;

    public LowStockSettings Clone() => new()
    {
        FilamentQuantityThreshold = FilamentQuantityThreshold,
        FilamentRemainingPercent = FilamentRemainingPercent,
        NozzleQuantityThreshold = NozzleQuantityThreshold
    };

    public void Normalize()
    {
        FilamentQuantityThreshold = Math.Min(100000, Math.Max(0, FilamentQuantityThreshold));
        FilamentRemainingPercent = Math.Min(100, Math.Max(1, FilamentRemainingPercent));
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

    public bool IsLowStock(NozzleStock nozzle) =>
        nozzle.Quantity > 0 && nozzle.Quantity <= NozzleQuantityThreshold;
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
            key.SetValue("LowStockNozzleQuantity", normalized.NozzleQuantityThreshold, RegistryValueKind.DWord);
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
