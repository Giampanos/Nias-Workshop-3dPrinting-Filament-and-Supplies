using System;
using System.Collections.Generic;
using System.Globalization;
using System.Linq;

namespace NiasWorkshop;

internal sealed class FilamentUsageMonth
{
    public string Month { get; set; } = "";
    public long Grams { get; set; }
    public int Events { get; set; }
}

internal sealed class SpendMonth
{
    public string Month { get; set; } = "";
    public decimal Amount { get; set; }
    public int Purchases { get; set; }
}

// Bounded event log stored inside the inventory snapshot (and therefore inside the EXE ADS data).
internal static class HistoryOperations
{
    public const int MaxEvents = 500;
    public const string TypeUsed = "Used";
    public const string TypeSpoolFinished = "SpoolFinished";
    public const string TypePurchase = "Purchase";
    public const string TypeRestore = "Restore";

    public static void Normalize(List<HistoryEvent>? history)
    {
        if (history is null) return;
        for (var i = history.Count - 1; i >= 0; i--)
        {
            if (history[i] is null) history.RemoveAt(i);
        }
        foreach (var entry in history)
        {
            if (entry.Id == Guid.Empty) entry.Id = Guid.NewGuid();
            entry.TimestampUtc = entry.TimestampUtc ?? "";
            entry.EventType = entry.EventType ?? "";
            entry.Category = entry.Category ?? "";
            entry.Summary = entry.Summary ?? "";
            entry.Brand = entry.Brand ?? "";
            entry.Type = entry.Type ?? "";
            entry.Color = entry.Color ?? "";
            entry.Notes = entry.Notes ?? "";
            entry.Grams = Math.Max(0, entry.Grams);
            entry.Quantity = Math.Max(0, entry.Quantity);
            entry.Amount = Math.Max(0m, entry.Amount);
        }
        if (history.Count > MaxEvents)
            history.RemoveRange(0, history.Count - MaxEvents);
    }

    public static HistoryEvent Add(InventoryData data, HistoryEvent entry)
    {
        if (data.History is null) data.History = new List<HistoryEvent>();
        data.History.Add(entry);
        if (data.History.Count > MaxEvents)
            data.History.RemoveRange(0, data.History.Count - MaxEvents);
        return entry;
    }

    public static string FormatTimestamp(DateTime? timestamp)
    {
        var value = timestamp ?? DateTime.UtcNow;
        var utc = value.Kind switch
        {
            DateTimeKind.Utc => value,
            DateTimeKind.Local => value.ToUniversalTime(),
            _ => DateTime.SpecifyKind(value, DateTimeKind.Utc)
        };
        return utc.ToString("O");
    }

    public static DateTime? ParseTimestampUtc(string? timestampUtc)
    {
        if (string.IsNullOrWhiteSpace(timestampUtc)) return null;
        if (DateTime.TryParse(timestampUtc, CultureInfo.InvariantCulture, DateTimeStyles.RoundtripKind, out var parsed))
            return parsed.Kind == DateTimeKind.Local ? parsed.ToUniversalTime() : parsed;
        return null;
    }

    public static HistoryEvent RecordUsed(InventoryData data, Spool spool, int grams, int spoolIndex, DateTime? timestamp = null)
    {
        grams = Math.Max(0, grams);
        var entry = new HistoryEvent
        {
            TimestampUtc = FormatTimestamp(timestamp),
            EventType = TypeUsed,
            Category = "Filament",
            Brand = spool.Brand,
            Type = spool.Type,
            Color = spool.Color,
            Grams = grams,
            Quantity = 1,
            Summary = $"Used {grams:N0} g of {spool.Brand} {spool.Type} · {spool.Color} (spool {spoolIndex + 1})",
            Notes = spoolIndex == 0 ? "Open spool" : ""
        };
        return Add(data, entry);
    }

    public static HistoryEvent RecordSpoolFinished(InventoryData data, Spool spool, int remainingGrams, int spoolIndex, DateTime? timestamp = null)
    {
        remainingGrams = Math.Max(0, remainingGrams);
        var entry = new HistoryEvent
        {
            TimestampUtc = FormatTimestamp(timestamp),
            EventType = TypeSpoolFinished,
            Category = "Filament",
            Brand = spool.Brand,
            Type = spool.Type,
            Color = spool.Color,
            Grams = remainingGrams,
            Quantity = 1,
            Summary = $"Finished spool of {spool.Brand} {spool.Type} · {spool.Color} ({remainingGrams:N0} g remaining, spool {spoolIndex + 1})"
        };
        return Add(data, entry);
    }

    public static HistoryEvent RecordPurchase(InventoryData data, ShoppingPurchaseResult result, DateTime? timestamp = null)
    {
        var item = result.PurchasedItem;
        var isFilament = result.AddedSpool is not null;
        var quantity = isFilament ? result.AddedSpool!.Quantity : result.AddedNozzle!.Quantity;
        var unitPrice = item is null ? 0m : InventoryOperations.ShoppingItemUnitPrice(item);
        var brand = isFilament ? result.AddedSpool!.Brand : result.AddedNozzle!.PrinterBrand;
        var type = isFilament ? result.AddedSpool!.Type : result.AddedNozzle!.System;
        var color = isFilament ? result.AddedSpool!.Color : "";
        var entry = new HistoryEvent
        {
            TimestampUtc = FormatTimestamp(timestamp),
            EventType = TypePurchase,
            Category = isFilament ? "Filament" : "Nozzle",
            Brand = brand,
            Type = type,
            Color = color,
            Quantity = Math.Max(0, quantity),
            Amount = Math.Max(0m, unitPrice) * Math.Max(0, quantity),
            Summary = isFilament
                ? $"Purchased {quantity} spool{(quantity == 1 ? "" : "s")} of {brand} {type} · {color}"
                : $"Purchased {quantity} nozzle{(quantity == 1 ? "" : "s")} of {brand} {type}",
            Notes = item?.Notes ?? ""
        };
        return Add(data, entry);
    }

    public static HistoryEvent RecordRestore(InventoryData data, string summary, DateTime? timestamp = null)
    {
        var entry = new HistoryEvent
        {
            TimestampUtc = FormatTimestamp(timestamp),
            EventType = TypeRestore,
            Category = "Backup",
            Summary = string.IsNullOrWhiteSpace(summary) ? "Restored backup" : summary.Trim(),
            Quantity = 1
        };
        return Add(data, entry);
    }

    public static List<HistoryEvent> RecentEvents(InventoryData data, int limit = 50)
    {
        if (data.History is null || limit <= 0) return new List<HistoryEvent>();
        return data.History
            .OrderByDescending(entry => ParseTimestampUtc(entry.TimestampUtc) ?? DateTime.MinValue)
            .ThenByDescending(entry => entry.TimestampUtc ?? "", StringComparer.Ordinal)
            .Take(limit)
            .ToList();
    }

    public static List<HistoryEvent> RecentFinishedSpools(InventoryData data, int limit = 10)
    {
        if (data.History is null || limit <= 0) return new List<HistoryEvent>();
        return data.History
            .Where(entry => string.Equals(entry.EventType, TypeSpoolFinished, StringComparison.OrdinalIgnoreCase))
            .OrderByDescending(entry => ParseTimestampUtc(entry.TimestampUtc) ?? DateTime.MinValue)
            .ThenByDescending(entry => entry.TimestampUtc ?? "", StringComparer.Ordinal)
            .Take(limit)
            .ToList();
    }

    public static List<FilamentUsageMonth> FilamentUsageByMonth(InventoryData data)
    {
        if (data.History is null) return new List<FilamentUsageMonth>();
        return data.History
            .Where(entry => string.Equals(entry.EventType, TypeUsed, StringComparison.OrdinalIgnoreCase) && entry.Grams > 0)
            .Select(entry => new { entry, Timestamp = ParseTimestampUtc(entry.TimestampUtc) })
            .Where(item => item.Timestamp.HasValue)
            .GroupBy(item => item.Timestamp!.Value.ToString("yyyy-MM", CultureInfo.InvariantCulture))
            .OrderByDescending(group => group.Key, StringComparer.Ordinal)
            .Select(group => new FilamentUsageMonth
            {
                Month = group.Key,
                Grams = group.Sum(item => (long)item.entry.Grams),
                Events = group.Count()
            })
            .ToList();
    }

    public static List<SpendMonth> SpendByMonth(InventoryData data)
    {
        if (data.History is null) return new List<SpendMonth>();
        return data.History
            .Where(entry => string.Equals(entry.EventType, TypePurchase, StringComparison.OrdinalIgnoreCase))
            .Select(entry => new { entry, Timestamp = ParseTimestampUtc(entry.TimestampUtc) })
            .Where(item => item.Timestamp.HasValue)
            .GroupBy(item => item.Timestamp!.Value.ToString("yyyy-MM", CultureInfo.InvariantCulture))
            .OrderByDescending(group => group.Key, StringComparer.Ordinal)
            .Select(group => new SpendMonth
            {
                Month = group.Key,
                Amount = group.Sum(item => item.entry.Amount),
                Purchases = group.Count()
            })
            .ToList();
    }

    public static long TotalFilamentUsed(InventoryData data) =>
        data.History?.Where(entry => string.Equals(entry.EventType, TypeUsed, StringComparison.OrdinalIgnoreCase))
            .Sum(entry => (long)Math.Max(0, entry.Grams)) ?? 0;

    public static decimal TotalPurchaseSpend(InventoryData data) =>
        data.History?.Where(entry => string.Equals(entry.EventType, TypePurchase, StringComparison.OrdinalIgnoreCase))
            .Sum(entry => Math.Max(0m, entry.Amount)) ?? 0m;

    public static int PurchaseCount(InventoryData data) =>
        data.History?.Count(entry => string.Equals(entry.EventType, TypePurchase, StringComparison.OrdinalIgnoreCase)) ?? 0;
}
