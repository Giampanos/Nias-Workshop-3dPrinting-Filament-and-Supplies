using System;
using System.Collections.Generic;
using System.Linq;

namespace NiasWorkshop;

internal sealed class ShoppingPurchaseResult
{
    public ShoppingItem? PurchasedItem { get; set; }
    public Spool? AddedSpool { get; set; }
    public NozzleStock? AddedNozzle { get; set; }
    public HistoryEvent? HistoryEvent { get; set; }
}

internal sealed class FilamentUseResult
{
    public Spool? Spool { get; set; }
    public int SpoolIndex { get; set; }
    public int GramsUsed { get; set; }
    public HistoryEvent? HistoryEvent { get; set; }
}

internal sealed class SpoolFinishResult
{
    public Spool? Spool { get; set; }
    public int SpoolIndex { get; set; }
    public int RemainingGrams { get; set; }
    public HistoryEvent? HistoryEvent { get; set; }
}

internal sealed class LowStockAddResult
{
    public List<ShoppingItem> Added { get; } = new();
    public int AlreadyOnList { get; set; }
}

internal static class InventoryOperations
{
    public static bool SameText(string? left, string? right) =>
        string.Equals((left ?? "").Trim(), (right ?? "").Trim(), StringComparison.OrdinalIgnoreCase);

    public static bool IsFilamentCategory(string? category) =>
        string.Equals((category ?? "").Trim(), "Filament", StringComparison.OrdinalIgnoreCase);

    public static bool MatchesSearch(string? query, params string?[] values)
    {
        var normalized = (query ?? "").Trim();
        if (normalized.Length == 0) return true;
        var terms = normalized.Split(new[] { ' ' }, StringSplitOptions.RemoveEmptyEntries);
        return terms.All(term => values.Any(value => value is not null && value.IndexOf(term, StringComparison.OrdinalIgnoreCase) >= 0));
    }

    public static Spool? FindDuplicateSpool(InventoryData data, Spool candidate) =>
        data.Spools.FirstOrDefault(s =>
            s.Id != candidate.Id &&
            SameText(s.Brand, candidate.Brand) &&
            SameText(s.Type, candidate.Type) &&
            SameText(s.Color, candidate.Color) &&
            SameText(s.Diameter, candidate.Diameter) &&
            s.SpoolWeightGrams == candidate.SpoolWeightGrams);

    public static NozzleStock? FindDuplicateNozzle(InventoryData data, NozzleStock candidate) =>
        data.Nozzles.FirstOrDefault(n =>
            n.Id != candidate.Id &&
            SameText(n.PrinterBrand, candidate.PrinterBrand) &&
            SameText(n.System, candidate.System) &&
            SameText(n.Diameter, candidate.Diameter) &&
            SameText(n.Material, candidate.Material));

    public static void MergeSpool(Spool existing, Spool incoming)
    {
        SpoolInventory.Normalize(existing);
        SpoolInventory.Normalize(incoming);
        existing.SpoolRemainings.AddRange(incoming.SpoolRemainings);
        SpoolInventory.Sync(existing);
        if (existing.PricePerSpool <= 0m && incoming.PricePerSpool > 0m)
            existing.PricePerSpool = incoming.PricePerSpool;
        if (string.IsNullOrWhiteSpace(existing.Notes) && !string.IsNullOrWhiteSpace(incoming.Notes))
            existing.Notes = incoming.Notes;
    }

    public static void MergeNozzle(NozzleStock existing, NozzleStock incoming)
    {
        existing.Quantity = Math.Max(0, existing.Quantity) + Math.Max(0, incoming.Quantity);
        if (existing.PricePerUnit <= 0m && incoming.PricePerUnit > 0m)
            existing.PricePerUnit = incoming.PricePerUnit;
        if (string.IsNullOrWhiteSpace(existing.Notes) && !string.IsNullOrWhiteSpace(incoming.Notes))
            existing.Notes = incoming.Notes;
    }

    public static ShoppingPurchaseResult? ConvertShoppingItemToInventory(InventoryData data, Guid shoppingItemId, DateTime? timestamp = null)
    {
        var stored = data.ShoppingList.FirstOrDefault(s => s.Id == shoppingItemId);
        if (stored is null) return null;

        var addedAt = (timestamp ?? DateTime.UtcNow).ToString("O");
        var result = new ShoppingPurchaseResult { PurchasedItem = stored };
        if (IsFilamentCategory(stored.Category))
        {
            var brand = string.IsNullOrWhiteSpace(stored.Brand) ? "Other" : stored.Brand.Trim();
            var weight = stored.SpoolWeightGrams > 0 ? stored.SpoolWeightGrams : 1000;
            var quantity = Math.Max(1, stored.Quantity);
            result.AddedSpool = new Spool
            {
                Brand = brand,
                Type = string.IsNullOrWhiteSpace(stored.Type) ? ReferenceCatalog.DefaultTypeForBrand(brand) : stored.Type.Trim(),
                Color = string.IsNullOrWhiteSpace(stored.Color) ? "Black" : stored.Color.Trim(),
                Diameter = string.IsNullOrWhiteSpace(stored.Diameter) ? "1.75 mm" : stored.Diameter.Trim(),
                SpoolWeightGrams = weight,
                Quantity = quantity,
                RemainingGrams = weight,
                SpoolRemainings = Enumerable.Repeat(weight, quantity).ToList(),
                PricePerSpool = Math.Max(0m, stored.PricePerSpool),
                Notes = stored.Notes,
                AddedAt = addedAt
            };
            data.Spools.Add(result.AddedSpool);
        }
        else
        {
            result.AddedNozzle = new NozzleStock
            {
                PrinterBrand = string.IsNullOrWhiteSpace(stored.Brand) ? "Other" : stored.Brand.Trim(),
                System = string.IsNullOrWhiteSpace(stored.Type) ? "Other / custom" : stored.Type.Trim(),
                Diameter = string.IsNullOrWhiteSpace(stored.Diameter) ? "0.4 mm" : stored.Diameter.Trim(),
                Material = string.IsNullOrWhiteSpace(stored.Material) ? "Brass" : stored.Material.Trim(),
                Quantity = Math.Max(1, stored.Quantity),
                PricePerUnit = Math.Max(0m, stored.PricePerUnit),
                Notes = stored.Notes,
                AddedAt = addedAt
            };
            data.Nozzles.Add(result.AddedNozzle);
        }
        data.ShoppingList.RemoveAll(s => s.Id == stored.Id);
        result.HistoryEvent = HistoryOperations.RecordPurchase(data, result, timestamp);
        return result;
    }

    public static void UndoShoppingPurchase(InventoryData data, ShoppingPurchaseResult result)
    {
        if (result.AddedSpool is not null) data.Spools.RemoveAll(s => s.Id == result.AddedSpool.Id);
        if (result.AddedNozzle is not null) data.Nozzles.RemoveAll(n => n.Id == result.AddedNozzle.Id);
        if (result.PurchasedItem is not null && data.ShoppingList.All(s => s.Id != result.PurchasedItem.Id))
            data.ShoppingList.Add(result.PurchasedItem);
        if (result.HistoryEvent is not null && data.History is not null)
            data.History.RemoveAll(entry => entry.Id == result.HistoryEvent.Id);
    }

    public static FilamentUseResult? RecordFilamentUse(InventoryData data, Guid spoolId, int spoolIndex, int grams, DateTime? timestamp = null)
    {
        var spool = data.Spools.FirstOrDefault(s => s.Id == spoolId);
        if (spool is null) return null;
        SpoolInventory.Normalize(spool);
        if (spool.SpoolRemainings.Count == 0 || grams <= 0) return null;
        if (spoolIndex < 0 || spoolIndex >= spool.SpoolRemainings.Count) spoolIndex = 0;
        var before = spool.SpoolRemainings[spoolIndex];
        if (before <= 0) return null;
        var actualUsed = Math.Min(before, grams);
        SpoolInventory.Consume(spool, spoolIndex, actualUsed);
        var entry = HistoryOperations.RecordUsed(data, spool, actualUsed, spoolIndex, timestamp);
        return new FilamentUseResult
        {
            Spool = spool,
            SpoolIndex = spoolIndex,
            GramsUsed = actualUsed,
            HistoryEvent = entry
        };
    }

    public static SpoolFinishResult? FinishSpoolAt(InventoryData data, Guid spoolId, int spoolIndex, DateTime? timestamp = null)
    {
        var spool = data.Spools.FirstOrDefault(s => s.Id == spoolId);
        if (spool is null) return null;
        SpoolInventory.Normalize(spool);
        if (spoolIndex < 0 || spoolIndex >= spool.SpoolRemainings.Count) return null;
        var remaining = spool.SpoolRemainings[spoolIndex];
        if (!SpoolInventory.FinishAt(spool, spoolIndex)) return null;
        var entry = HistoryOperations.RecordSpoolFinished(data, spool, remaining, spoolIndex, timestamp);
        return new SpoolFinishResult
        {
            Spool = spool,
            SpoolIndex = spoolIndex,
            RemainingGrams = remaining,
            HistoryEvent = entry
        };
    }

    public static LowStockAddResult AddLowStockToShoppingList(InventoryData data, LowStockSettings settings, DateTime? timestamp = null)
    {
        var addedAt = (timestamp ?? DateTime.UtcNow).ToString("O");
        var result = new LowStockAddResult();
        foreach (var spool in data.Spools.Where(settings.IsLowStock).OrderBy(s => s.Brand).ThenBy(s => s.Type).ThenBy(s => s.Color))
        {
            if (data.ShoppingList.Any(item =>
                    IsFilamentCategory(item.Category) &&
                    SameText(item.Brand, spool.Brand) &&
                    SameText(item.Type, spool.Type) &&
                    SameText(item.Color, spool.Color) &&
                    SameText(item.Diameter, spool.Diameter)))
            {
                result.AlreadyOnList++;
                continue;
            }
            var item = new ShoppingItem
            {
                Category = "Filament",
                Brand = spool.Brand,
                Type = spool.Type,
                Color = spool.Color,
                Diameter = spool.Diameter,
                SpoolWeightGrams = spool.SpoolWeightGrams,
                Name = $"{spool.Brand} {spool.Type} · {spool.Color}",
                Quantity = 1,
                PricePerSpool = spool.PricePerSpool,
                PricePerUnit = 0m,
                Unit = "spools",
                AddedAt = addedAt
            };
            data.ShoppingList.Add(item);
            result.Added.Add(item);
        }
        foreach (var nozzle in data.Nozzles.Where(settings.IsLowStock).OrderBy(n => n.PrinterBrand).ThenBy(n => n.System).ThenBy(n => n.Diameter))
        {
            if (data.ShoppingList.Any(item =>
                    !IsFilamentCategory(item.Category) &&
                    SameText(item.Brand, nozzle.PrinterBrand) &&
                    SameText(item.Type, nozzle.System) &&
                    SameText(item.Diameter, nozzle.Diameter) &&
                    SameText(item.Material, nozzle.Material)))
            {
                result.AlreadyOnList++;
                continue;
            }
            var item = new ShoppingItem
            {
                Category = "Nozzle",
                Brand = nozzle.PrinterBrand,
                Type = nozzle.System,
                Diameter = nozzle.Diameter,
                Material = nozzle.Material,
                SpoolWeightGrams = 0,
                Name = $"{nozzle.PrinterBrand} {nozzle.System} · {nozzle.Diameter} {nozzle.Material}",
                Quantity = 1,
                PricePerSpool = 0m,
                PricePerUnit = nozzle.PricePerUnit,
                Unit = "pcs",
                AddedAt = addedAt
            };
            data.ShoppingList.Add(item);
            result.Added.Add(item);
        }
        return result;
    }

    public static void RemoveShoppingItems(InventoryData data, IEnumerable<ShoppingItem> items)
    {
        var ids = new HashSet<Guid>(items.Select(item => item.Id));
        data.ShoppingList.RemoveAll(item => ids.Contains(item.Id));
    }

    public static decimal CalculateInventoryValue(InventoryData data)
    {
        decimal total = 0;
        foreach (var spool in data.Spools.Where(s => s.Quantity > 0)) total += spool.PricePerSpool * spool.Quantity;
        foreach (var nozzle in data.Nozzles.Where(n => n.Quantity > 0)) total += nozzle.PricePerUnit * nozzle.Quantity;
        return total;
    }

    public static decimal ShoppingItemUnitPrice(ShoppingItem item) =>
        IsFilamentCategory(item.Category) ? item.PricePerSpool : item.PricePerUnit;

    public static decimal CalculateShoppingEstimate(InventoryData data) =>
        data.ShoppingList.Sum(item => ShoppingItemUnitPrice(item) * Math.Max(0, item.Quantity));

    public static List<Spool> SortSpools(IEnumerable<Spool> source, int sortIndex) => sortIndex switch
    {
        1 => source.OrderBy(s => s.Type).ThenBy(s => s.Brand).ThenBy(s => s.Color).ToList(),
        2 => source.OrderByDescending(s => s.Quantity).ThenBy(s => s.Brand).ThenBy(s => s.Type).ToList(),
        3 => source.OrderBy(s => s.Quantity).ThenBy(s => s.Brand).ThenBy(s => s.Type).ToList(),
        4 => source.OrderByDescending(s => s.AddedAt ?? "", StringComparer.Ordinal).ThenBy(s => s.Brand).ThenBy(s => s.Type).ToList(),
        _ => source.OrderBy(s => s.Brand).ThenBy(s => s.Type).ThenBy(s => s.Color).ToList()
    };

    public static List<NozzleStock> SortNozzles(IEnumerable<NozzleStock> source, int sortIndex) => sortIndex switch
    {
        1 => source.OrderBy(n => n.System).ThenBy(n => n.PrinterBrand).ThenBy(n => n.Diameter).ToList(),
        2 => source.OrderByDescending(n => n.Quantity).ThenBy(n => n.PrinterBrand).ThenBy(n => n.System).ToList(),
        3 => source.OrderBy(n => n.Quantity).ThenBy(n => n.PrinterBrand).ThenBy(n => n.System).ToList(),
        4 => source.OrderByDescending(n => n.AddedAt ?? "", StringComparer.Ordinal).ThenBy(n => n.PrinterBrand).ThenBy(n => n.System).ToList(),
        _ => source.OrderBy(n => n.PrinterBrand).ThenBy(n => n.System).ThenBy(n => n.Diameter).ToList()
    };

    public static List<ShoppingItem> SortShopping(IEnumerable<ShoppingItem> source, int sortIndex) => sortIndex switch
    {
        1 => source.OrderBy(s => s.Category).ThenBy(s => s.Type).ThenBy(s => s.Name).ToList(),
        2 => source.OrderByDescending(s => s.Quantity).ThenBy(s => s.Name).ToList(),
        3 => source.OrderBy(s => s.Quantity).ThenBy(s => s.Name).ToList(),
        4 => source.OrderByDescending(s => s.AddedAt ?? "", StringComparer.Ordinal).ThenBy(s => s.Name).ToList(),
        _ => source.OrderBy(s => s.Name).ToList()
    };
}

internal static class BackupOperations
{
    public static EmbeddedStore.BackupItem? SelectBySlot(IEnumerable<EmbeddedStore.BackupItem> backups, int slot) =>
        backups.FirstOrDefault(backup => backup.Slot == slot);

    public static InventoryData PrepareRestore(EmbeddedStore.BackupItem selected) =>
        EmbeddedStore.Clone(selected.Data);
}
