using System;
using System.Linq;
using System.Text;

namespace NiasWorkshop;

// Printable labels so each physical spool can be matched to its tracked entry.
internal static class LabelService
{
    public static string BuildSpoolLabels(InventoryData data, DateTime printedAt)
    {
        var report = new StringBuilder();
        report.AppendLine("NIAS WORKSHOP · SPOOL LABELS");
        report.AppendLine($"Printed {printedAt:yyyy-MM-dd HH:mm}");
        var spools = data.Spools
            .Where(spool => spool.Quantity > 0)
            .OrderBy(spool => spool.Brand)
            .ThenBy(spool => spool.Type)
            .ThenBy(spool => spool.Color)
            .ToList();
        if (spools.Count == 0)
        {
            report.AppendLine();
            report.AppendLine("No spools are in stock.");
            return report.ToString();
        }
        foreach (var spool in spools)
        {
            var remainings = spool.SpoolRemainings is { Count: > 0 }
                ? spool.SpoolRemainings
                : Enumerable.Repeat(spool.RemainingGrams, Math.Max(1, spool.Quantity)).ToList();
            for (var index = 0; index < remainings.Count; index++)
            {
                report.AppendLine();
                report.AppendLine($"{spool.Brand} · {spool.Type} · {spool.Color}");
                report.AppendLine($"{spool.SpoolWeightGrams:N0} g spool · {spool.Diameter} · spool {index + 1} of {remainings.Count}");
                var price = spool.PricePerSpool > 0
                    ? $" · {spool.PricePerSpool:0.00} ({InsightsService.CostPerGram(spool):0.000}/g)"
                    : "";
                report.AppendLine($"{remainings[index]:N0} g remaining{price}");
                report.AppendLine($"ID {ShortId(spool.Id)}-{index + 1}");
                report.AppendLine("------------------------------------------------");
            }
        }
        return report.ToString();
    }

    public static string BuildResinBottleLabels(InventoryData data, DateTime printedAt)
    {
        var report = new StringBuilder();
        report.AppendLine("NIAS WORKSHOP · RESIN BOTTLE LABELS");
        report.AppendLine($"Printed {printedAt:yyyy-MM-dd HH:mm}");
        var bottles = data.ResinBottles
            .Where(bottle => bottle.Quantity > 0)
            .OrderBy(bottle => bottle.Brand)
            .ThenBy(bottle => bottle.Type)
            .ThenBy(bottle => bottle.Color)
            .ToList();
        if (bottles.Count == 0)
        {
            report.AppendLine();
            report.AppendLine("No resin bottles are in stock.");
            return report.ToString();
        }
        foreach (var bottle in bottles)
        {
            var remainings = bottle.BottleRemainings is { Count: > 0 }
                ? bottle.BottleRemainings
                : Enumerable.Repeat(bottle.RemainingGrams, Math.Max(1, bottle.Quantity)).ToList();
            for (var index = 0; index < remainings.Count; index++)
            {
                report.AppendLine();
                report.AppendLine($"{bottle.Brand} · {bottle.Type} · {bottle.Color}");
                report.AppendLine($"{bottle.BottleWeightGrams:N0} g bottle · bottle {index + 1} of {remainings.Count}");
                var price = bottle.PricePerBottle > 0
                    ? $" · {bottle.PricePerBottle:0.00} ({InsightsService.CostPerGram(bottle):0.000}/g)"
                    : "";
                report.AppendLine($"{remainings[index]:N0} g remaining{price}");
                report.AppendLine($"ID {ShortId(bottle.Id)}-{index + 1}");
                report.AppendLine("------------------------------------------------");
            }
        }
        return report.ToString();
    }

    public static string BuildInventoryLabels(InventoryData data, DateTime printedAt)
    {
        var hasSpools = data.Spools.Any(spool => spool.Quantity > 0);
        var hasResin = data.ResinBottles.Any(bottle => bottle.Quantity > 0);
        if (hasSpools && hasResin)
            return BuildSpoolLabels(data, printedAt) + Environment.NewLine + BuildResinBottleLabels(data, printedAt);
        return hasResin ? BuildResinBottleLabels(data, printedAt) : BuildSpoolLabels(data, printedAt);
    }

    public static string ShortId(Guid id) => id.ToString("N").Substring(0, 6).ToUpperInvariant();
}
