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

    public static string ShortId(Guid id) => id.ToString("N").Substring(0, 6).ToUpperInvariant();
}
