using System;
using System.Globalization;
using System.Linq;
using System.Text;

namespace NiasWorkshop;

internal static class ExportService
{
    public const string InventoryCsvHeader = "Category,Brand,Type,Color,Diameter,Material,SpoolWeightGrams,Quantity,SpoolRemainings,OpenSpoolRemainingGrams,TotalRemainingGrams,PriceEach,TotalValue,Notes";
    public const string ShoppingCsvHeader = "Category,Name,Brand,Type,Color,Diameter,Material,SpoolWeightGrams,Quantity,Unit,PriceEach,EstimatedTotal,Notes";
    public const string HistoryCsvHeader = "TimestampUtc,EventType,Category,Brand,Type,Color,Grams,Quantity,Amount,Summary,Notes";

    public static string BuildInventoryText(InventoryData data, DateTime exportedAt)
    {
        var spools = data.Spools.OrderBy(s => s.Brand).ThenBy(s => s.Type).ThenBy(s => s.Color).ToList();
        var resins = data.ResinBottles.OrderBy(b => b.Brand).ThenBy(b => b.Type).ThenBy(b => b.Color).ToList();
        var nozzles = data.Nozzles.OrderBy(n => n.PrinterBrand).ThenBy(n => n.System).ThenBy(n => n.Diameter).ToList();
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
                report.AppendLine($"    Price: {spool.PricePerSpool:0.00} each · Remaining value: {InventoryOperations.SpoolRemainingValue(spool):0.00}");
            if (!string.IsNullOrWhiteSpace(spool.Notes)) report.AppendLine($"    Notes: {spool.Notes}");
        }
        report.AppendLine();
        report.AppendLine("RESIN");
        if (resins.Count == 0) report.AppendLine("  (none)");
        foreach (var bottle in resins)
        {
            report.AppendLine($"  {bottle.Brand} · {bottle.Type} · {bottle.Color}");
            var details = $"{bottle.BottleWeightGrams:N0} g bottle · Qty: {bottle.Quantity}";
            if (bottle.Quantity <= 0) details += " · Empty / used up";
            else if (bottle.Quantity == 1) details += $" · Remaining: {ResinBottleInventory.OpenRemaining(bottle):N0} g";
            else
            {
                var perBottle = string.Join(", ", bottle.BottleRemainings.Select(grams => grams.ToString("N0") + " g"));
                details += $" · Open bottle: {ResinBottleInventory.OpenRemaining(bottle):N0} g · Per bottle: {perBottle}";
            }
            report.AppendLine($"    {details}");
            if (bottle.PricePerBottle > 0)
                report.AppendLine($"    Price: {bottle.PricePerBottle:0.00} each · Remaining value: {InventoryOperations.ResinRemainingValue(bottle):0.00}");
            if (!string.IsNullOrWhiteSpace(bottle.Notes)) report.AppendLine($"    Notes: {bottle.Notes}");
        }
        report.AppendLine();
        report.AppendLine("NOZZLES");
        if (nozzles.Count == 0) report.AppendLine("  (none)");
        foreach (var nozzle in nozzles)
        {
            report.AppendLine($"  {nozzle.PrinterBrand} · {nozzle.System}");
            var nozzleDetails = $"{nozzle.Diameter} · {nozzle.Material} · Qty: {nozzle.Quantity}";
            if (nozzle.Quantity <= 0) nozzleDetails += " · Empty / used up";
            report.AppendLine($"    {nozzleDetails}");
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
        report.AppendLine(InventoryCsvHeader);
        foreach (var spool in data.Spools.OrderBy(s => s.Brand).ThenBy(s => s.Type).ThenBy(s => s.Color))
        {
            var totalRemaining = spool.SpoolRemainings.Sum(r => (long)Math.Max(0, r));
            var perSpool = string.Join(";", spool.SpoolRemainings.Select(r => Math.Max(0, r).ToString(CultureInfo.InvariantCulture)));
            report.AppendLine(string.Join(",",
                Csv("Filament"),
                Csv(spool.Brand),
                Csv(spool.Type),
                Csv(spool.Color),
                Csv(spool.Diameter),
                Csv(""),
                Csv(spool.SpoolWeightGrams.ToString(CultureInfo.InvariantCulture)),
                Csv(spool.Quantity.ToString(CultureInfo.InvariantCulture)),
                Csv(perSpool),
                Csv(SpoolInventory.OpenRemaining(spool).ToString(CultureInfo.InvariantCulture)),
                Csv(totalRemaining.ToString(CultureInfo.InvariantCulture)),
                Csv(spool.PricePerSpool.ToString("0.00", CultureInfo.InvariantCulture)),
                Csv(InventoryOperations.SpoolRemainingValue(spool).ToString("0.00", CultureInfo.InvariantCulture)),
                Csv(spool.Notes)));
        }
        foreach (var bottle in data.ResinBottles.OrderBy(b => b.Brand).ThenBy(b => b.Type).ThenBy(b => b.Color))
        {
            var totalRemaining = bottle.BottleRemainings.Sum(r => (long)Math.Max(0, r));
            var perBottle = string.Join(";", bottle.BottleRemainings.Select(r => Math.Max(0, r).ToString(CultureInfo.InvariantCulture)));
            report.AppendLine(string.Join(",",
                Csv("Resin"),
                Csv(bottle.Brand),
                Csv(bottle.Type),
                Csv(bottle.Color),
                Csv(""),
                Csv(""),
                Csv(bottle.BottleWeightGrams.ToString(CultureInfo.InvariantCulture)),
                Csv(bottle.Quantity.ToString(CultureInfo.InvariantCulture)),
                Csv(perBottle),
                Csv(ResinBottleInventory.OpenRemaining(bottle).ToString(CultureInfo.InvariantCulture)),
                Csv(totalRemaining.ToString(CultureInfo.InvariantCulture)),
                Csv(bottle.PricePerBottle.ToString("0.00", CultureInfo.InvariantCulture)),
                Csv(InventoryOperations.ResinRemainingValue(bottle).ToString("0.00", CultureInfo.InvariantCulture)),
                Csv(bottle.Notes)));
        }
        foreach (var nozzle in data.Nozzles.OrderBy(n => n.PrinterBrand).ThenBy(n => n.System).ThenBy(n => n.Diameter))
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

    public static string BuildShoppingCsv(InventoryData data)
    {
        var report = new StringBuilder();
        report.AppendLine(ShoppingCsvHeader);
        foreach (var item in data.ShoppingList.OrderBy(item => item.Category).ThenBy(item => item.Name))
        {
            var price = InventoryOperations.ShoppingItemUnitPrice(item);
            report.AppendLine(string.Join(",",
                Csv(item.Category),
                Csv(item.Name),
                Csv(item.Brand),
                Csv(item.Type),
                Csv(item.Color),
                Csv(item.Diameter),
                Csv(item.Material),
                Csv(item.SpoolWeightGrams.ToString(CultureInfo.InvariantCulture)),
                Csv(Math.Max(0, item.Quantity).ToString(CultureInfo.InvariantCulture)),
                Csv(item.Unit),
                Csv(price.ToString("0.00", CultureInfo.InvariantCulture)),
                Csv((price * Math.Max(0, item.Quantity)).ToString("0.00", CultureInfo.InvariantCulture)),
                Csv(item.Notes)));
        }
        return report.ToString();
    }

    public static string BuildHistoryCsv(InventoryData data)
    {
        var report = new StringBuilder();
        report.AppendLine(HistoryCsvHeader);
        foreach (var entry in HistoryOperations.RecentEvents(data, int.MaxValue))
        {
            report.AppendLine(string.Join(",",
                Csv(entry.TimestampUtc),
                Csv(entry.EventType),
                Csv(entry.Category),
                Csv(entry.Brand),
                Csv(entry.Type),
                Csv(entry.Color),
                Csv(Math.Max(0, entry.Grams).ToString(CultureInfo.InvariantCulture)),
                Csv(Math.Max(0, entry.Quantity).ToString(CultureInfo.InvariantCulture)),
                Csv(Math.Max(0m, entry.Amount).ToString("0.00", CultureInfo.InvariantCulture)),
                Csv(entry.Summary),
                Csv(entry.Notes)));
        }
        return report.ToString();
    }

    public static string BuildHistoryText(InventoryData data, DateTime generatedAt)
    {
        var report = new StringBuilder();
        report.AppendLine("Nias Workshop — Usage history");
        report.AppendLine($"Generated: {generatedAt:yyyy-MM-dd HH:mm}");
        report.AppendLine();
        report.AppendLine($"Filament used in total: {HistoryOperations.TotalFilamentUsed(data):N0} g");
        report.AppendLine($"Resin used in total: {HistoryOperations.TotalResinUsed(data):N0} g");
        report.AppendLine($"Recorded purchase spend: {HistoryOperations.TotalPurchaseSpend(data):0.00} in {HistoryOperations.PurchaseCount(data)} purchase events");
        report.AppendLine();
        report.AppendLine("FILAMENT USED PER MONTH");
        var usage = HistoryOperations.FilamentUsageByMonth(data);
        if (usage.Count == 0) report.AppendLine("  (none)");
        foreach (var month in usage.Take(24))
            report.AppendLine($"  {month.Month}: {month.Grams:N0} g across {month.Events} use events");
        report.AppendLine();
        report.AppendLine("RESIN USED PER MONTH");
        var resinUsage = HistoryOperations.ResinUsageByMonth(data);
        if (resinUsage.Count == 0) report.AppendLine("  (none)");
        foreach (var month in resinUsage.Take(24))
            report.AppendLine($"  {month.Month}: {month.Grams:N0} g across {month.Events} use events");
        report.AppendLine();
        report.AppendLine("USAGE BY BRAND (LAST 90 DAYS)");
        var brands = InsightsService.UsageByBrand(data.History);
        if (brands.Count == 0) report.AppendLine("  (none)");
        foreach (var brand in brands)
            report.AppendLine($"  {brand.Brand}: {brand.Grams:N0} g across {brand.Events} use events");
        report.AppendLine();
        report.AppendLine("RECENT ACTIVITY");
        var events = HistoryOperations.RecentEvents(data, 100);
        if (events.Count == 0) report.AppendLine("  (none)");
        foreach (var entry in events)
        {
            var timestamp = HistoryOperations.ParseTimestampUtc(entry.TimestampUtc);
            var when = timestamp.HasValue ? timestamp.Value.ToLocalTime().ToString("yyyy-MM-dd HH:mm") : "unknown time";
            report.AppendLine($"  {when}  [{entry.EventType}]  {entry.Summary}");
        }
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
