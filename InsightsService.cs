using System;
using System.Collections.Generic;
using System.Globalization;
using System.Linq;

namespace NiasWorkshop;

internal sealed class BrandUsage
{
    public string Brand { get; set; } = "";
    public long Grams { get; set; }
    public int Events { get; set; }
}

internal sealed class RunOutForecast
{
    public long RemainingGrams { get; set; }
    public double GramsPerDay { get; set; }
    public DateTime? RunOutUtc { get; set; }
}

// Small analytics on top of the bounded history log: recent usage rate per
// filament, projected run-out dates and usage grouped by brand.
internal static class InsightsService
{
    public const int ForecastWindowDays = 30;
    public const int BrandWindowDays = 90;

    public static RunOutForecast Forecast(Spool spool, IEnumerable<HistoryEvent>? history, DateTime? nowUtc = null)
    {
        var now = nowUtc ?? DateTime.UtcNow;
        var remaining = spool.SpoolRemainings is { Count: > 0 }
            ? spool.SpoolRemainings.Sum(r => (long)Math.Max(0, r))
            : Math.Max(0, spool.RemainingGrams) * (long)Math.Max(0, spool.Quantity);
        var rate = DailyUsage(history, spool.Brand, spool.Type, spool.Color, now, ForecastWindowDays);
        DateTime? runOut = rate > 0 && remaining > 0 ? now.AddDays(remaining / rate) : null;
        return new RunOutForecast { RemainingGrams = remaining, GramsPerDay = rate, RunOutUtc = runOut };
    }

    public static double DailyUsage(IEnumerable<HistoryEvent>? history, string? brand, string? type, string? color, DateTime nowUtc, int windowDays = ForecastWindowDays)
    {
        if (history is null || windowDays <= 0) return 0;
        var since = nowUtc.AddDays(-windowDays);
        var until = nowUtc.AddDays(1);
        long grams = 0;
        foreach (var entry in history)
        {
            if (!IsUsageEvent(entry) || entry.Grams <= 0) continue;
            var timestamp = HistoryOperations.ParseTimestampUtc(entry.TimestampUtc);
            if (timestamp is null || timestamp < since || timestamp > until) continue;
            if (!InventoryOperations.SameText(entry.Brand, brand) ||
                !InventoryOperations.SameText(entry.Type, type) ||
                !InventoryOperations.SameText(entry.Color, color)) continue;
            grams += entry.Grams;
        }
        return grams / (double)windowDays;
    }

    public static List<BrandUsage> UsageByBrand(IEnumerable<HistoryEvent>? history, DateTime? nowUtc = null, int windowDays = BrandWindowDays)
    {
        var now = nowUtc ?? DateTime.UtcNow;
        var since = now.AddDays(-Math.Max(1, windowDays));
        var until = now.AddDays(1);
        var groups = new Dictionary<string, BrandUsage>(StringComparer.OrdinalIgnoreCase);
        foreach (var entry in history ?? Enumerable.Empty<HistoryEvent>())
        {
            if (!IsUsageEvent(entry) || entry.Grams <= 0) continue;
            var timestamp = HistoryOperations.ParseTimestampUtc(entry.TimestampUtc);
            if (timestamp is null || timestamp < since || timestamp > until) continue;
            var brand = string.IsNullOrWhiteSpace(entry.Brand) ? "Unknown brand" : entry.Brand.Trim();
            if (!groups.TryGetValue(brand, out var usage))
            {
                usage = new BrandUsage { Brand = brand };
                groups[brand] = usage;
            }
            usage.Grams += entry.Grams;
            usage.Events++;
        }
        return groups.Values
            .OrderByDescending(usage => usage.Grams)
            .ThenBy(usage => usage.Brand, StringComparer.OrdinalIgnoreCase)
            .ToList();
    }

    public static decimal CostPerGram(Spool spool) =>
        spool.SpoolWeightGrams > 0 ? Math.Max(0m, spool.PricePerSpool) / spool.SpoolWeightGrams : 0m;

    public static string RunOutText(RunOutForecast forecast) =>
        forecast.RunOutUtc is null
            ? ""
            : $"~{forecast.GramsPerDay:0.#} g/day · runs out ~{forecast.RunOutUtc.Value.ToLocalTime():yyyy-MM-dd}";

    private static bool IsUsageEvent(HistoryEvent entry) =>
        string.Equals((entry.EventType ?? "").Trim(), HistoryOperations.TypeUsed, StringComparison.OrdinalIgnoreCase);
}
