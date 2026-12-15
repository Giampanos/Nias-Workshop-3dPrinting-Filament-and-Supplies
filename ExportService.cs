using System;
using System.Globalization;
using System.Linq;
using System.Text;

namespace NiasWorkshop;

internal static class ExportService
{
    public static string BuildInventoryText(InventoryData data, DateTime exportedAt)
    {
        var spools = data.Spools.Where(s => s.Quantity > 0).OrderBy(s => s.Brand).ThenBy(s => s.Type).ThenBy(s => s.Color).ToList();
        var nozzles = data.Nozzles.Where(n => n.Quantity > 0).OrderBy(n => n.PrinterBrand).ThenBy(n => n.System).ThenBy(n => n.Diameter).ToList();
        const string programName = "Nias Workshop 3D Printing Filament & Supplies";
        var report = new StringBuilder();
        report.AppendLine(programName);
        report.AppendLine($"Inventory list - {exportedAt:yyyy-MM-dd HH:mm}");
        report.AppendLine();
        report.AppendLine("FILAMENT");
        if (spools.Count == 0) report.AppendLine("  (none)");
        foreach (var spool in spools)
        {
            report.AppendLine($"  {spool.Brand} · {spool.Type} · {spool.Color}");
            var details = $"{spool.SpoolWeightGrams:N0} g spool · {spool.Diameter} · Qty: {spool.Quantity}";
            if (spool.Quantity <= 0) details += " · Empty / used up";
            else if (spool.Quantity == 1) details += $" · Remaining: {SpoolInventory.OpenRemaining(spool):N0} g";
            else
            {
                var perSpool = string.Join(", ", spool.SpoolRemainings.Select(grams => grams.ToString("N0") + " g"));
                details += $" · Open spool: {SpoolInventory.OpenRemaining(spool):N0} g · Per spool: {perSpool}";
            }
            report.AppendLine($"    {details}");
            if (spool.PricePerSpool > 0)
                report.AppendLine($"    Price: {spool.PricePerSpool:0.00} each · Value: {spool.PricePerSpool * spool.Quantity:0.00}");
            if (!string.IsNullOrWhiteSpace(spool.Notes)) report.AppendLine($"    Notes: {spool.Notes}");
        }
        report.AppendLine();
        report.AppendLine("NOZZLES");
        if (nozzles.Count == 0) report.AppendLine("  (none)");
        foreach (var nozzle in nozzles)
        {
            report.AppendLine($"  {nozzle.PrinterBrand} · {nozzle.System}");
            report.AppendLine($"    {nozzle.Diameter} · {nozzle.Material} · Qty: {nozzle.Quantity}");
            if (nozzle.PricePerUnit > 0)
                report.AppendLine($"    Price: {nozzle.PricePerUnit:0.00} each · Value: {nozzle.PricePerUnit * nozzle.Quantity:0.00}");
            if (!string.IsNullOrWhiteSpace(nozzle.Notes)) report.AppendLine($"    Notes: {nozzle.Notes}");
        }
        report.AppendLine();
        report.AppendLine($"TOTAL INVENTORY VALUE: {InventoryOperations.CalculateInventoryValue(data).ToString("0.00", CultureInfo.CurrentCulture)}");
        return report.ToString();
    }

    public static string BuildInventoryCsv(InventoryData data)
    {
        var report = new StringBuilder();
        report.AppendLine("Category,Brand,Type,Color,Diameter,Material,SpoolWeightGrams,Quantity,OpenSpoolRemainingGrams,TotalRemainingGrams,PriceEach,TotalValue,Notes");
        foreach (var spool in data.Spools.Where(s => s.Quantity > 0).OrderBy(s => s.Brand).ThenBy(s => s.Type).ThenBy(s => s.Color))
        {
            var totalRemaining = spool.SpoolRemainings.Sum(r => (long)Math.Max(0, r));
            report.AppendLine(string.Join(",",
                Csv("Filament"),
                Csv(spool.Brand),
                Csv(spool.Type),
                Csv(spool.Color),
                Csv(spool.Diameter),
                Csv(""),
                Csv(spool.SpoolWeightGrams.ToString(CultureInfo.InvariantCulture)),
                Csv(spool.Quantity.ToString(CultureInfo.InvariantCulture)),
                Csv(SpoolInventory.OpenRemaining(spool).ToString(CultureInfo.InvariantCulture)),
                Csv(totalRemaining.ToString(CultureInfo.InvariantCulture)),
                Csv(spool.PricePerSpool.ToString("0.00", CultureInfo.InvariantCulture)),
                Csv((spool.PricePerSpool * spool.Quantity).ToString("0.00", CultureInfo.InvariantCulture)),
                Csv(spool.Notes)));
        }
        foreach (var nozzle in data.Nozzles.Where(n => n.Quantity > 0).OrderBy(n => n.PrinterBrand).ThenBy(n => n.System).ThenBy(n => n.Diameter))
        {
            report.AppendLine(string.Join(",",
                Csv("Nozzle"),
                Csv(nozzle.PrinterBrand),
                Csv(nozzle.System),
                Csv(""),
                Csv(nozzle.Diameter),
                Csv(nozzle.Material),
                Csv(""),
                Csv(nozzle.Quantity.ToString(CultureInfo.InvariantCulture)),
                Csv(""),
                Csv(""),
                Csv(nozzle.PricePerUnit.ToString("0.00", CultureInfo.InvariantCulture)),
                Csv((nozzle.PricePerUnit * nozzle.Quantity).ToString("0.00", CultureInfo.InvariantCulture)),
                Csv(nozzle.Notes)));
        }
        return report.ToString();
    }

    public static string BuildShoppingListText(InventoryData data, DateTime generatedAt)
    {
        var report = new StringBuilder();
        report.AppendLine("Nias Workshop — Shopping list");
        report.AppendLine($"Generated: {generatedAt:yyyy-MM-dd HH:mm}");
        report.AppendLine();
        var items = data.ShoppingList
            .OrderBy(item => item.Category)
            .ThenBy(item => item.Name)
            .ToList();
        if (items.Count == 0)
        {
            report.AppendLine("(No items)");
            return report.ToString();
        }
        foreach (var item in items)
        {
            var price = InventoryOperations.ShoppingItemUnitPrice(item);
            var line = $"[{item.Category}] {item.Name} — {item.Quantity} {item.Unit}";
            if (price > 0)
                line += $" · {price:0.00} each · est. {price * Math.Max(0, item.Quantity):0.00}";
            report.AppendLine(line);
            if (!string.IsNullOrWhiteSpace(item.Notes)) report.AppendLine($"    Notes: {item.Notes}");
        }
        report.AppendLine();
        report.AppendLine($"ESTIMATED TOTAL: {InventoryOperations.CalculateShoppingEstimate(data).ToString("0.00", CultureInfo.CurrentCulture)}");
        return report.ToString();
    }

    private static string Csv(string? value)
    {
        var text = value ?? "";
        if (text.IndexOfAny([',', '"', '\r', '\n']) >= 0 || text != text.Trim())
            return "\"" + text.Replace("\"", "\"\"") + "\"";
        return text;
    }
}
