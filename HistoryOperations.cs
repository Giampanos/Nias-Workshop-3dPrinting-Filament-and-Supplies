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
// Lifetime and monthly totals live in HistoryTotals so they survive when old events roll off the cap.
internal static class HistoryOperations
{
    public const int MaxEvents = 500;
    public const string TypeUsed = "Used";
    public const string TypeSpoolFinished = "SpoolFinished";
    public const string TypeBottleFinished = "BottleFinished";
    public const string TypePurchase = "Purchase";
    public const string TypeRestore = "Restore";
    public const string TypeAdded = "Added";
    public const string TypeEdited = "Edited";
    public const string TypeDeleted = "Deleted";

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

    public static void NormalizeTotals(InventoryData data)
    {
        if (data.HistoryTotals is null) data.HistoryTotals = new HistoryTotals();
        var totals = data.HistoryTotals;
        if (totals.Months is null) totals.Months = new Dictionary<string, MonthHistoryTotals>();

        foreach (var key in totals.Months.Keys.ToList())
        {
            var month = totals.Months[key];
            if (month is null)
            {
                totals.Months.Remove(key);
                continue;
            }
            month.FilamentUsedGrams = Math.Max(0, month.FilamentUsedGrams);
            month.FilamentUseEvents = Math.Max(0, month.FilamentUseEvents);
            month.ResinUsedGrams = Math.Max(0, month.ResinUsedGrams);
            month.ResinUseEvents = Math.Max(0, month.ResinUseEvents);
            month.PurchaseSpend = Math.Max(0m, month.PurchaseSpend);
            month.PurchaseEvents = Math.Max(0, month.PurchaseEvents);
        }
        totals.TotalFilamentUsedGrams = Math.Max(0, totals.TotalFilamentUsedGrams);
        totals.TotalResinUsedGrams = Math.Max(0, totals.TotalResinUsedGrams);
        totals.TotalPurchaseSpend = Math.Max(0m, totals.TotalPurchaseSpend);
        totals.PurchaseCount = Math.Max(0, totals.PurchaseCount);

        // Older snapshots (and backups from before HistoryTotals existed) only have the event log.
        // Backfill once from retained events when the totals block is empty.
        if (IsEmpty(totals) && data.History is { Count: > 0 } && data.History.Any(IsAccountedEvent))
            RebuildTotals(data);
    }

    public static HistoryEvent Add(InventoryData data, HistoryEvent entry)
    {
        if (data.History is null) data.History = new List<HistoryEvent>();
        var totals = EnsureTotals(data);
        data.History.Add(entry);
        Accumulate(totals, entry);
        if (data.History.Count > MaxEvents)
            data.History.RemoveRange(0, data.History.Count - MaxEvents);
        return entry;
    }

    public static void Remove(InventoryData data, HistoryEvent? entry)
    {
        if (entry is null || data.History is null) return;
        var removed = data.History.RemoveAll(item => item.Id == entry.Id);
        if (removed > 0 && data.HistoryTotals is not null)
            Subtract(data.HistoryTotals, entry);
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

    public static HistoryEvent RecordResinUsed(InventoryData data, ResinBottle bottle, int grams, int bottleIndex, DateTime? timestamp = null)
    {
        grams = Math.Max(0, grams);
        var entry = new HistoryEvent
        {
            TimestampUtc = FormatTimestamp(timestamp),
            EventType = TypeUsed,
            Category = "Resin",
            Brand = bottle.Brand,
            Type = bottle.Type,
            Color = bottle.Color,
            Grams = grams,
            Quantity = 1,
            Summary = $"Used {grams:N0} g of {bottle.Brand} {bottle.Type} · {bottle.Color} (bottle {bottleIndex + 1})",
            Notes = bottleIndex == 0 ? "Open bottle" : ""
        };
        return Add(data, entry);
    }

    public static HistoryEvent RecordResinFinished(InventoryData data, ResinBottle bottle, int remainingGrams, int bottleIndex, DateTime? timestamp = null)
    {
        remainingGrams = Math.Max(0, remainingGrams);
        var entry = new HistoryEvent
        {
            TimestampUtc = FormatTimestamp(timestamp),
            EventType = TypeBottleFinished,
            Category = "Resin",
            Brand = bottle.Brand,
            Type = bottle.Type,
            Color = bottle.Color,
            Grams = remainingGrams,
            Quantity = 1,
            Summary = $"Finished bottle of {bottle.Brand} {bottle.Type} · {bottle.Color} ({remainingGrams:N0} g remaining, bottle {bottleIndex + 1})"
        };
        return Add(data, entry);
    }

    public static HistoryEvent RecordPurchase(InventoryData data, ShoppingPurchaseResult result, DateTime? timestamp = null)
    {
        var item = result.PurchasedItem;
        var isFilament = result.IsFilament || result.AddedSpool is not null || result.MergedSpool is not null;
        var isResin = !isFilament && (result.IsResin || result.AddedResin is not null || result.MergedResin is not null);
        var purchasedQuantity = result.PurchasedQuantity > 0
            ? result.PurchasedQuantity
            : isFilament
                ? result.AddedSpool?.Quantity ?? result.MergedSpool?.Quantity ?? 0
                : isResin
                    ? result.AddedResin?.Quantity ?? result.MergedResin?.Quantity ?? 0
                    : result.AddedNozzle?.Quantity ?? result.MergedNozzle?.Quantity ?? 0;
        var quantity = Math.Max(0, purchasedQuantity);
        var unitPrice = item is null ? 0m : InventoryOperations.ShoppingItemUnitPrice(item);
        var brand = isFilament
            ? (result.AddedSpool ?? result.MergedSpool)?.Brand ?? ""
            : isResin
                ? (result.AddedResin ?? result.MergedResin)?.Brand ?? ""
                : (result.AddedNozzle ?? result.MergedNozzle)?.PrinterBrand ?? "";
        var type = isFilament
            ? (result.AddedSpool ?? result.MergedSpool)?.Type ?? ""
            : isResin
                ? (result.AddedResin ?? result.MergedResin)?.Type ?? ""
                : (result.AddedNozzle ?? result.MergedNozzle)?.System ?? "";
        var color = isFilament
            ? (result.AddedSpool ?? result.MergedSpool)?.Color ?? ""
            : isResin
                ? (result.AddedResin ?? result.MergedResin)?.Color ?? ""
                : "";
        var entry = new HistoryEvent
        {
            TimestampUtc = FormatTimestamp(timestamp),
            EventType = TypePurchase,
            Category = isFilament ? "Filament" : isResin ? "Resin" : "Nozzle",
            Brand = brand,
            Type = type,
            Color = color,
            Quantity = quantity,
            Amount = Math.Max(0m, unitPrice) * quantity,
            Summary = isFilament
                ? $"Purchased {quantity} spool{(quantity == 1 ? "" : "s")} of {brand} {type} · {color}"
                : isResin
                    ? $"Purchased {quantity} bottle{(quantity == 1 ? "" : "s")} of {brand} {type} · {color}"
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

    public static HistoryEvent RecordChange(InventoryData data, string eventType, string category, string summary, string notes = "", DateTime? timestamp = null)
    {
        var entry = new HistoryEvent
        {
            TimestampUtc = FormatTimestamp(timestamp),
            EventType = eventType ?? "",
            Category = category ?? "",
            Summary = string.IsNullOrWhiteSpace(summary) ? "" : summary.Trim(),
            Notes = notes ?? "",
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

    public static List<HistoryEvent> RecentFinishedResin(InventoryData data, int limit = 10)
    {
        if (data.History is null || limit <= 0) return new List<HistoryEvent>();
        return data.History
            .Where(entry => string.Equals(entry.EventType, TypeBottleFinished, StringComparison.OrdinalIgnoreCase))
            .OrderByDescending(entry => ParseTimestampUtc(entry.TimestampUtc) ?? DateTime.MinValue)
            .ThenByDescending(entry => entry.TimestampUtc ?? "", StringComparer.Ordinal)
            .Take(limit)
            .ToList();
    }

    public static List<FilamentUsageMonth> FilamentUsageByMonth(InventoryData data)
    {
        var totals = EnsureTotals(data);
        return totals.Months
            .Where(pair => pair.Value is not null && pair.Value.FilamentUseEvents > 0)
            .OrderByDescending(pair => pair.Key, StringComparer.Ordinal)
            .Select(pair => new FilamentUsageMonth
            {
                Month = pair.Key,
                Grams = pair.Value.FilamentUsedGrams,
                Events = pair.Value.FilamentUseEvents
            })
            .ToList();
    }

    public static List<FilamentUsageMonth> ResinUsageByMonth(InventoryData data)
    {
        var totals = EnsureTotals(data);
        return totals.Months
            .Where(pair => pair.Value is not null && pair.Value.ResinUseEvents > 0)
            .OrderByDescending(pair => pair.Key, StringComparer.Ordinal)
            .Select(pair => new FilamentUsageMonth
            {
                Month = pair.Key,
                Grams = pair.Value.ResinUsedGrams,
                Events = pair.Value.ResinUseEvents
            })
            .ToList();
    }

    public static List<SpendMonth> SpendByMonth(InventoryData data)
    {
        var totals = EnsureTotals(data);
        return totals.Months
            .Where(pair => pair.Value is not null && pair.Value.PurchaseEvents > 0)
            .OrderByDescending(pair => pair.Key, StringComparer.Ordinal)
            .Select(pair => new SpendMonth
            {
                Month = pair.Key,
                Amount = pair.Value.PurchaseSpend,
                Purchases = pair.Value.PurchaseEvents
            })
            .ToList();
    }

    public static long TotalFilamentUsed(InventoryData data) => EnsureTotals(data).TotalFilamentUsedGrams;

    public static long TotalResinUsed(InventoryData data) => EnsureTotals(data).TotalResinUsedGrams;

    public static decimal TotalPurchaseSpend(InventoryData data) => EnsureTotals(data).TotalPurchaseSpend;

    public static int PurchaseCount(InventoryData data) => EnsureTotals(data).PurchaseCount;

    private static HistoryTotals EnsureTotals(InventoryData data)
    {
        if (data.HistoryTotals is null) data.HistoryTotals = new HistoryTotals();
        if (data.HistoryTotals.Months is null) data.HistoryTotals.Months = new Dictionary<string, MonthHistoryTotals>();
        if (IsEmpty(data.HistoryTotals) && data.History is { Count: > 0 } && data.History.Any(IsAccountedEvent))
            RebuildTotals(data);
        return data.HistoryTotals;
    }

    private static void RebuildTotals(InventoryData data)
    {
        var totals = new HistoryTotals();
        if (data.History is not null)
            foreach (var entry in data.History)
                Accumulate(totals, entry);
        data.HistoryTotals = totals;
    }

    private static bool IsEmpty(HistoryTotals totals) =>
        totals.TotalFilamentUsedGrams == 0 &&
        totals.TotalResinUsedGrams == 0 &&
        totals.TotalPurchaseSpend == 0m &&
        totals.PurchaseCount == 0 &&
        totals.Months.Count == 0;

    private static bool IsAccountedEvent(HistoryEvent entry)
    {
        if (entry is null) return false;
        var type = (entry.EventType ?? "").Trim();
        return string.Equals(type, TypeUsed, StringComparison.OrdinalIgnoreCase) ||
               string.Equals(type, TypePurchase, StringComparison.OrdinalIgnoreCase);
    }

    private static void Accumulate(HistoryTotals totals, HistoryEvent entry)
    {
        if (totals.Months is null) totals.Months = new Dictionary<string, MonthHistoryTotals>();
        var type = (entry.EventType ?? "").Trim();
        var isUsed = string.Equals(type, TypeUsed, StringComparison.OrdinalIgnoreCase) && Math.Max(0, entry.Grams) > 0;
        var isPurchase = string.Equals(type, TypePurchase, StringComparison.OrdinalIgnoreCase);
        if (!isUsed && !isPurchase) return;

        var monthKey = MonthKey(entry.TimestampUtc);
        MonthHistoryTotals? month = null;
        if (monthKey is not null)
        {
            if (!totals.Months.TryGetValue(monthKey, out month) || month is null)
            {
                month = new MonthHistoryTotals();
                totals.Months[monthKey] = month;
            }
        }

        if (isUsed)
        {
            var grams = Math.Max(0, entry.Grams);
            if (IsResinEntry(entry))
            {
                totals.TotalResinUsedGrams += grams;
                if (month is not null)
                {
                    month.ResinUsedGrams += grams;
                    month.ResinUseEvents++;
                }
            }
            else
            {
                totals.TotalFilamentUsedGrams += grams;
                if (month is not null)
                {
                    month.FilamentUsedGrams += grams;
                    month.FilamentUseEvents++;
                }
            }
        }
        else
        {
            var amount = Math.Max(0m, entry.Amount);
            totals.TotalPurchaseSpend += amount;
            totals.PurchaseCount++;
            if (month is not null)
            {
                month.PurchaseSpend += amount;
                month.PurchaseEvents++;
            }
        }
    }

    private static bool IsResinEntry(HistoryEvent entry) =>
        string.Equals((entry.Category ?? "").Trim(), "Resin", StringComparison.OrdinalIgnoreCase);

    private static void Subtract(HistoryTotals totals, HistoryEvent entry)
    {
        if (totals.Months is null) totals.Months = new Dictionary<string, MonthHistoryTotals>();
        var type = (entry.EventType ?? "").Trim();
        var isUsed = string.Equals(type, TypeUsed, StringComparison.OrdinalIgnoreCase) && Math.Max(0, entry.Grams) > 0;
        var isPurchase = string.Equals(type, TypePurchase, StringComparison.OrdinalIgnoreCase);
        if (!isUsed && !isPurchase) return;

        var monthKey = MonthKey(entry.TimestampUtc);
        totals.Months.TryGetValue(monthKey ?? "", out var month);

        if (isUsed)
        {
            var grams = Math.Max(0, entry.Grams);
            if (IsResinEntry(entry))
            {
                totals.TotalResinUsedGrams = Math.Max(0, totals.TotalResinUsedGrams - grams);
                if (month is not null)
                {
                    month.ResinUsedGrams = Math.Max(0, month.ResinUsedGrams - grams);
                    month.ResinUseEvents = Math.Max(0, month.ResinUseEvents - 1);
                }
            }
            else
            {
                totals.TotalFilamentUsedGrams = Math.Max(0, totals.TotalFilamentUsedGrams - grams);
                if (month is not null)
                {
                    month.FilamentUsedGrams = Math.Max(0, month.FilamentUsedGrams - grams);
                    month.FilamentUseEvents = Math.Max(0, month.FilamentUseEvents - 1);
                }
            }
        }
        else
        {
            var amount = Math.Max(0m, entry.Amount);
            totals.TotalPurchaseSpend = Math.Max(0m, totals.TotalPurchaseSpend - amount);
            totals.PurchaseCount = Math.Max(0, totals.PurchaseCount - 1);
            if (month is not null)
            {
                month.PurchaseSpend = Math.Max(0m, month.PurchaseSpend - amount);
                month.PurchaseEvents = Math.Max(0, month.PurchaseEvents - 1);
            }
        }

        if (monthKey is not null && month is not null &&
            month.FilamentUsedGrams == 0 && month.FilamentUseEvents == 0 &&
            month.ResinUsedGrams == 0 && month.ResinUseEvents == 0 &&
            month.PurchaseSpend == 0m && month.PurchaseEvents == 0)
        {
            totals.Months.Remove(monthKey);
        }
    }

    private static string? MonthKey(string? timestampUtc)
    {
        var timestamp = ParseTimestampUtc(timestampUtc);
        return timestamp?.ToString("yyyy-MM", CultureInfo.InvariantCulture);
    }
}
