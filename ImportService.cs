using System;
using System.Collections.Generic;
using System.Globalization;
using System.Linq;
using System.Text;

namespace NiasWorkshop;

internal sealed class CsvImportResult
{
    public List<Spool> Spools { get; } = new();
    public List<NozzleStock> Nozzles { get; } = new();
    public List<string> Errors { get; } = new();
    public int RowsRead { get; set; }
    public int RowCount => Spools.Count + Nozzles.Count;
}

// Bulk entry from the same CSV format the app exports, so a spreadsheet can be
// used to prepare inventory and then be appended/merged in one step.
internal static class ImportService
{
    public static string BuildTemplate()
    {
        var report = new StringBuilder();
        report.AppendLine(ExportService.InventoryCsvHeader);
        report.AppendLine("Filament,Bambu Lab,PLA Basic,Black,1.75 mm,,1000,2,400;1000,400,1400,21.99,39.98,Shelf A");
        report.AppendLine("Nozzle,Bambu Lab,A1,,0.4 mm,Brass,,2,,,,9.50,19.00,Drawer 2");
        return report.ToString();
    }

    public static CsvImportResult Parse(string text)
    {
        var result = new CsvImportResult();
        var rows = ParseRows(text ?? "");
        if (rows.Count == 0)
        {
            result.Errors.Add("The file is empty.");
            return result;
        }

        var headerIndex = rows.FindIndex(row => row.Any(cell => Normalize(cell) == "category"));
        if (headerIndex < 0)
        {
            result.Errors.Add("No header row found. The first row must contain the exported CSV column names (Category, Brand, Type, …).");
            return result;
        }

        var columns = new Dictionary<string, int>(StringComparer.OrdinalIgnoreCase);
        for (var index = 0; index < rows[headerIndex].Count; index++)
        {
            var name = Normalize(rows[headerIndex][index]);
            if (name.Length > 0 && !columns.ContainsKey(name)) columns[name] = index;
        }
        if (!columns.ContainsKey("category") || !columns.ContainsKey("brand"))
        {
            result.Errors.Add("The header row must contain at least Category and Brand columns.");
            return result;
        }

        for (var rowIndex = headerIndex + 1; rowIndex < rows.Count; rowIndex++)
        {
            var row = rows[rowIndex];
            var lineNumber = rowIndex + 1;
            if (row.All(cell => string.IsNullOrWhiteSpace(cell))) continue;
            result.RowsRead++;
            var category = Cell(row, columns, "category").Trim();
            try
            {
                if (InventoryOperations.IsFilamentCategory(category))
                    result.Spools.Add(ReadSpool(row, columns));
                else if (category.Equals("Nozzle", StringComparison.OrdinalIgnoreCase))
                    result.Nozzles.Add(ReadNozzle(row, columns));
                else
                    result.Errors.Add($"Row {lineNumber}: unknown category “{category}”.");
            }
            catch (FormatException ex)
            {
                result.Errors.Add($"Row {lineNumber}: {ex.Message}");
            }
        }

        if (result.RowCount == 0 && result.Errors.Count == 0)
            result.Errors.Add("The file contains no filament or nozzle rows.");
        return result;
    }

    private static Spool ReadSpool(List<string> row, Dictionary<string, int> columns)
    {
        var brand = Cell(row, columns, "brand").Trim();
        var type = Cell(row, columns, "type").Trim();
        if (brand.Length == 0 && type.Length == 0)
            throw new FormatException("filament rows need a brand or type.");
        var weight = ParseInt(Cell(row, columns, "spoolweightgrams"), 1000);
        weight = Math.Min(100000, Math.Max(1, weight));
        var quantity = Math.Min(100000, Math.Max(0, ParseInt(Cell(row, columns, "quantity"), 1)));
        var remainings = new List<int>();
        var perSpool = Cell(row, columns, "spoolremainings");
        if (!string.IsNullOrWhiteSpace(perSpool))
        {
            foreach (var part in perSpool.Split([';', '|'], StringSplitOptions.RemoveEmptyEntries))
            {
                if (!int.TryParse(part.Trim(), NumberStyles.Integer, CultureInfo.InvariantCulture, out var grams))
                    throw new FormatException($"“{part.Trim()}” is not a valid spool remaining value.");
                remainings.Add(Math.Min(weight, Math.Max(0, grams)));
            }
        }
        if (remainings.Count == 0)
        {
            var open = ParseInt(Cell(row, columns, "openspoolremaininggrams"), -1);
            var total = ParseInt(Cell(row, columns, "totalremaininggrams"), -1);
            var starting = open >= 0 ? open : total >= 0 ? total / Math.Max(1, quantity) : weight;
            starting = Math.Min(weight, Math.Max(0, starting));
            remainings.AddRange(Enumerable.Repeat(starting, quantity));
        }
        else if (quantity > remainings.Count)
        {
            remainings.AddRange(Enumerable.Repeat(weight, quantity - remainings.Count));
        }
        else if (remainings.Count > quantity)
        {
            remainings = remainings.Take(quantity).ToList();
        }
        var spool = new Spool
        {
            Brand = brand.Length == 0 ? "Other" : brand,
            Type = type.Length == 0 ? ReferenceCatalog.DefaultTypeForBrand(brand) : type,
            Color = DefaultIfEmpty(Cell(row, columns, "color"), "Black"),
            Diameter = DefaultIfEmpty(Cell(row, columns, "diameter"), "1.75 mm"),
            PricePerSpool = ParseDecimal(Cell(row, columns, "priceeach")),
            Notes = Cell(row, columns, "notes").Trim(),
            AddedAt = DateTime.UtcNow.ToString("O")
        };
        SpoolInventory.ApplyExplicitEdit(spool, remainings, weight);
        if (quantity == 0) SpoolInventory.SetQuantity(spool, 0);
        return spool;
    }

    private static NozzleStock ReadNozzle(List<string> row, Dictionary<string, int> columns)
    {
        var brand = Cell(row, columns, "brand").Trim();
        var system = Cell(row, columns, "type").Trim();
        if (brand.Length == 0 && system.Length == 0)
            throw new FormatException("nozzle rows need a brand or system.");
        return new NozzleStock
        {
            PrinterBrand = brand.Length == 0 ? "Other" : brand,
            System = DefaultIfEmpty(system, "Other / custom"),
            Diameter = DefaultIfEmpty(Cell(row, columns, "diameter"), "0.4 mm"),
            Material = DefaultIfEmpty(Cell(row, columns, "material"), "Brass"),
            Quantity = Math.Min(100000, Math.Max(0, ParseInt(Cell(row, columns, "quantity"), 1))),
            PricePerUnit = ParseDecimal(Cell(row, columns, "priceeach")),
            Notes = Cell(row, columns, "notes").Trim(),
            AddedAt = DateTime.UtcNow.ToString("O")
        };
    }

    private static string Cell(List<string> row, Dictionary<string, int> columns, string name) =>
        columns.TryGetValue(name, out var index) && index >= 0 && index < row.Count ? row[index] : "";

    private static string DefaultIfEmpty(string? value, string fallback) =>
        string.IsNullOrWhiteSpace(value) ? fallback : value!.Trim();

    private static int ParseInt(string? value, int fallback) =>
        int.TryParse((value ?? "").Trim(), NumberStyles.Integer, CultureInfo.InvariantCulture, out var parsed) ? parsed : fallback;

    private static decimal ParseDecimal(string? value) =>
        decimal.TryParse((value ?? "").Trim(), NumberStyles.Number, CultureInfo.InvariantCulture, out var parsed) ? Math.Max(0m, parsed) : 0m;

    private static string Normalize(string? value) =>
        new string((value ?? "").Where(char.IsLetterOrDigit).ToArray()).ToLowerInvariant();

    internal static List<List<string>> ParseRows(string text)
    {
        var rows = new List<List<string>>();
        var row = new List<string>();
        var field = new StringBuilder();
        var inQuotes = false;
        for (var index = 0; index < text.Length; index++)
        {
            var character = text[index];
            if (inQuotes)
            {
                if (character == '"')
                {
                    if (index + 1 < text.Length && text[index + 1] == '"')
                    {
                        field.Append('"');
                        index++;
                    }
                    else
                    {
                        inQuotes = false;
                    }
                }
                else
                {
                    field.Append(character);
                }
                continue;
            }
            switch (character)
            {
                case '"':
                    inQuotes = true;
                    break;
                case ',':
                    row.Add(field.ToString());
                    field.Clear();
                    break;
                case '\r':
                    break;
                case '\n':
                    row.Add(field.ToString());
                    field.Clear();
                    rows.Add(row);
                    row = new List<string>();
                    break;
                default:
                    field.Append(character);
                    break;
            }
        }
        if (field.Length > 0 || row.Count > 0)
        {
            row.Add(field.ToString());
            rows.Add(row);
        }
        return rows
            .Where(cells => cells.Any(cell => !string.IsNullOrWhiteSpace(cell)))
            .ToList();
    }
}
