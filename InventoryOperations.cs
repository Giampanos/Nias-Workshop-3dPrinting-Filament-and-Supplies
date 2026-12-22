using System;
using System.Collections.Generic;
using System.Linq;

namespace NiasWorkshop;

internal sealed class ShoppingPurchaseResult
{
    public ShoppingItem? PurchasedItem { get; set; }
    public Spool? AddedSpool { get; set; }
    public ResinBottle? AddedResin { get; set; }
    public NozzleStock? AddedNozzle { get; set; }
    public Spool? MergedSpool { get; set; }
    public ResinBottle? MergedResin { get; set; }
    public NozzleStock? MergedNozzle { get; set; }
    public Spool? PreviousSpool { get; set; }
    public ResinBottle? PreviousResin { get; set; }
    public NozzleStock? PreviousNozzle { get; set; }
    public bool IsFilament { get; set; }
    public bool IsResin { get; set; }
    public int PurchasedQuantity { get; set; }
    public HistoryEvent? HistoryEvent { get; set; }
}

internal sealed class ResinUseResult
{
    public ResinBottle? Bottle { get; set; }
    public int BottleIndex { get; set; }
    public int GramsUsed { get; set; }
    public HistoryEvent? HistoryEvent { get; set; }
}

internal sealed class ResinFinishResult
{
    public ResinBottle? Bottle { get; set; }
    public int BottleIndex { get; set; }
    public int RemainingGrams { get; set; }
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

    public static bool IsResinCategory(string? category) =>
        string.Equals((category ?? "").Trim(), "Resin", StringComparison.OrdinalIgnoreCase);

    public static bool IsNozzleCategory(string? category) =>
        string.Equals((category ?? "").Trim(), "Nozzle", StringComparison.OrdinalIgnoreCase);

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

    public static ResinBottle? FindDuplicateResinBottle(InventoryData data, ResinBottle candidate) =>
        data.ResinBottles.FirstOrDefault(b =>
            b.Id != candidate.Id &&
            SameText(b.Brand, candidate.Brand) &&
            SameText(b.Type, candidate.Type) &&
            SameText(b.Color, candidate.Color) &&
            b.BottleWeightGrams == candidate.BottleWeightGrams);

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

    public static void MergeResinBottle(ResinBottle existing, ResinBottle incoming)
    {
        ResinBottleInventory.Normalize(existing);
        ResinBottleInventory.Normalize(incoming);
        existing.BottleRemainings.AddRange(incoming.BottleRemainings);
        ResinBottleInventory.Sync(existing);
        if (existing.PricePerBottle <= 0m && incoming.PricePerBottle > 0m)
            existing.PricePerBottle = incoming.PricePerBottle;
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

    public static Spool? FindDuplicateSpoolForPurchase(InventoryData data, ShoppingItem item)
    {
        if (item is null || !IsFilamentCategory(item.Category)) return null;
        return FindDuplicateSpool(data, CreateSpoolFromShoppingItem(item, null));
    }

    public static ResinBottle? FindDuplicateResinForPurchase(InventoryData data, ShoppingItem item)
    {
        if (item is null || !IsResinCategory(item.Category)) return null;
        return FindDuplicateResinBottle(data, CreateResinBottleFromShoppingItem(item, null));
    }

    public static NozzleStock? FindDuplicateNozzleForPurchase(InventoryData data, ShoppingItem item)
    {
        if (item is null || !IsNozzleCategory(item.Category)) return null;
        return FindDuplicateNozzle(data, CreateNozzleFromShoppingItem(item, null));
    }

    public static ShoppingPurchaseResult? ConvertShoppingItemToInventory(InventoryData data, Guid shoppingItemId, DateTime? timestamp = null, bool mergeWithExisting = false)
    {
        var stored = data.ShoppingList.FirstOrDefault(s => s.Id == shoppingItemId);
        if (stored is null) return null;

        var result = new ShoppingPurchaseResult
        {
            PurchasedItem = stored,
            IsFilament = IsFilamentCategory(stored.Category),
            IsResin = IsResinCategory(stored.Category),
            PurchasedQuantity = Math.Max(1, stored.Quantity)
        };
        if (result.IsFilament)
        {
            var candidate = CreateSpoolFromShoppingItem(stored, timestamp);
            var duplicate = mergeWithExisting ? FindDuplicateSpool(data, candidate) : null;
            if (duplicate is not null)
            {
                result.PreviousSpool = CloneSpool(duplicate);
                result.MergedSpool = duplicate;
                MergeSpool(duplicate, candidate);
            }
            else
            {
                result.AddedSpool = candidate;
                data.Spools.Add(candidate);
            }
        }
        else if (result.IsResin)
        {
            var candidate = CreateResinBottleFromShoppingItem(stored, timestamp);
            var duplicate = mergeWithExisting ? FindDuplicateResinBottle(data, candidate) : null;
            if (duplicate is not null)
            {
                result.PreviousResin = CloneResinBottle(duplicate);
                result.MergedResin = duplicate;
                MergeResinBottle(duplicate, candidate);
            }
            else
            {
                result.AddedResin = candidate;
                data.ResinBottles.Add(candidate);
            }
        }
        else
        {
            var candidate = CreateNozzleFromShoppingItem(stored, timestamp);
            var duplicate = mergeWithExisting ? FindDuplicateNozzle(data, candidate) : null;
            if (duplicate is not null)
            {
                result.PreviousNozzle = CloneNozzle(duplicate);
                result.MergedNozzle = duplicate;
                MergeNozzle(duplicate, candidate);
            }
            else
            {
                result.AddedNozzle = candidate;
                data.Nozzles.Add(candidate);
            }
        }
        data.ShoppingList.RemoveAll(s => s.Id == stored.Id);
        result.HistoryEvent = HistoryOperations.RecordPurchase(data, result, timestamp);
        return result;
    }

    public static void UndoShoppingPurchase(InventoryData data, ShoppingPurchaseResult result)
    {
        if (result.AddedSpool is not null) data.Spools.RemoveAll(s => s.Id == result.AddedSpool.Id);
        if (result.AddedResin is not null) data.ResinBottles.RemoveAll(b => b.Id == result.AddedResin.Id);
        if (result.AddedNozzle is not null) data.Nozzles.RemoveAll(n => n.Id == result.AddedNozzle.Id);
        if (result.MergedSpool is not null && result.PreviousSpool is not null)
        {
            var target = data.Spools.FirstOrDefault(s => s.Id == result.MergedSpool.Id);
            if (target is not null)
                CopySpoolState(result.PreviousSpool, target);
            else
                data.Spools.Add(CloneSpool(result.PreviousSpool));
        }
        if (result.MergedResin is not null && result.PreviousResin is not null)
        {
            var target = data.ResinBottles.FirstOrDefault(b => b.Id == result.MergedResin.Id);
            if (target is not null)
                CopyResinState(result.PreviousResin, target);
            else
                data.ResinBottles.Add(CloneResinBottle(result.PreviousResin));
        }
        if (result.MergedNozzle is not null && result.PreviousNozzle is not null)
        {
            var target = data.Nozzles.FirstOrDefault(n => n.Id == result.MergedNozzle.Id);
            if (target is not null)
                CopyNozzleState(result.PreviousNozzle, target);
            else
                data.Nozzles.Add(CloneNozzle(result.PreviousNozzle));
        }
        if (result.PurchasedItem is not null && data.ShoppingList.All(s => s.Id != result.PurchasedItem.Id))
            data.ShoppingList.Add(result.PurchasedItem);
        HistoryOperations.Remove(data, result.HistoryEvent);
    }

    private static Spool CreateSpoolFromShoppingItem(ShoppingItem stored, DateTime? timestamp)
    {
        var addedAt = (timestamp ?? DateTime.UtcNow).ToString("O");
        var brand = string.IsNullOrWhiteSpace(stored.Brand) ? "Other" : stored.Brand.Trim();
        var weight = stored.SpoolWeightGrams > 0 ? stored.SpoolWeightGrams : 1000;
        var quantity = Math.Max(1, stored.Quantity);
        return new Spool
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
    }

    private static ResinBottle CreateResinBottleFromShoppingItem(ShoppingItem stored, DateTime? timestamp)
    {
        var addedAt = (timestamp ?? DateTime.UtcNow).ToString("O");
        var brand = string.IsNullOrWhiteSpace(stored.Brand) ? "Other" : stored.Brand.Trim();
        var weight = stored.SpoolWeightGrams > 0 ? stored.SpoolWeightGrams : 1000;
        var quantity = Math.Max(1, stored.Quantity);
        return new ResinBottle
        {
            Brand = brand,
            Type = string.IsNullOrWhiteSpace(stored.Type) ? ReferenceCatalog.DefaultResinTypeForBrand(brand) : stored.Type.Trim(),
            Color = string.IsNullOrWhiteSpace(stored.Color) ? "Black" : stored.Color.Trim(),
            BottleWeightGrams = weight,
            Quantity = quantity,
            RemainingGrams = weight,
            BottleRemainings = Enumerable.Repeat(weight, quantity).ToList(),
            PricePerBottle = Math.Max(0m, stored.PricePerSpool),
            Notes = stored.Notes,
            AddedAt = addedAt
        };
    }

    private static NozzleStock CreateNozzleFromShoppingItem(ShoppingItem stored, DateTime? timestamp)
    {
        var addedAt = (timestamp ?? DateTime.UtcNow).ToString("O");
        return new NozzleStock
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
    }

    private static Spool CloneSpool(Spool source) => new()
    {
        Id = source.Id,
        Brand = source.Brand,
        Type = source.Type,
        Color = source.Color,
        Diameter = source.Diameter,
        SpoolWeightGrams = source.SpoolWeightGrams,
        Quantity = source.Quantity,
        RemainingGrams = source.RemainingGrams,
        SpoolRemainings = source.SpoolRemainings?.ToList() ?? new List<int>(),
        PricePerSpool = source.PricePerSpool,
        Notes = source.Notes,
        AddedAt = source.AddedAt
    };

    private static ResinBottle CloneResinBottle(ResinBottle source) => new()
    {
        Id = source.Id,
        Brand = source.Brand,
        Type = source.Type,
        Color = source.Color,
        BottleWeightGrams = source.BottleWeightGrams,
        Quantity = source.Quantity,
        RemainingGrams = source.RemainingGrams,
        BottleRemainings = source.BottleRemainings?.ToList() ?? new List<int>(),
        PricePerBottle = source.PricePerBottle,
        Notes = source.Notes,
        AddedAt = source.AddedAt
    };

    private static NozzleStock CloneNozzle(NozzleStock source) => new()
    {
        Id = source.Id,
        PrinterBrand = source.PrinterBrand,
        System = source.System,
        Diameter = source.Diameter,
        Material = source.Material,
        Quantity = source.Quantity,
        PricePerUnit = source.PricePerUnit,
        Notes = source.Notes,
        AddedAt = source.AddedAt
    };

    private static void CopySpoolState(Spool source, Spool target)
    {
        target.Brand = source.Brand;
        target.Type = source.Type;
        target.Color = source.Color;
        target.Diameter = source.Diameter;
        target.SpoolWeightGrams = source.SpoolWeightGrams;
        target.Quantity = source.Quantity;
        target.RemainingGrams = source.RemainingGrams;
        target.SpoolRemainings = source.SpoolRemainings?.ToList() ?? new List<int>();
        target.PricePerSpool = source.PricePerSpool;
        target.Notes = source.Notes;
        target.AddedAt = source.AddedAt;
    }

    private static void CopyResinState(ResinBottle source, ResinBottle target)
    {
        target.Brand = source.Brand;
        target.Type = source.Type;
        target.Color = source.Color;
        target.BottleWeightGrams = source.BottleWeightGrams;
        target.Quantity = source.Quantity;
        target.RemainingGrams = source.RemainingGrams;
        target.BottleRemainings = source.BottleRemainings?.ToList() ?? new List<int>();
        target.PricePerBottle = source.PricePerBottle;
        target.Notes = source.Notes;
        target.AddedAt = source.AddedAt;
    }

    private static void CopyNozzleState(NozzleStock source, NozzleStock target)
    {
        target.PrinterBrand = source.PrinterBrand;
        target.System = source.System;
        target.Diameter = source.Diameter;
        target.Material = source.Material;
        target.Quantity = source.Quantity;
        target.PricePerUnit = source.PricePerUnit;
        target.Notes = source.Notes;
        target.AddedAt = source.AddedAt;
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

    public static ResinUseResult? RecordResinUse(InventoryData data, Guid bottleId, int bottleIndex, int grams, DateTime? timestamp = null)
    {
        var bottle = data.ResinBottles.FirstOrDefault(b => b.Id == bottleId);
        if (bottle is null) return null;
        ResinBottleInventory.Normalize(bottle);
        if (bottle.BottleRemainings.Count == 0 || grams <= 0) return null;
        if (bottleIndex < 0 || bottleIndex >= bottle.BottleRemainings.Count) bottleIndex = 0;
        var before = bottle.BottleRemainings[bottleIndex];
        if (before <= 0) return null;
        var actualUsed = Math.Min(before, grams);
        ResinBottleInventory.Consume(bottle, bottleIndex, actualUsed);
        var entry = HistoryOperations.RecordResinUsed(data, bottle, actualUsed, bottleIndex, timestamp);
        return new ResinUseResult
        {
            Bottle = bottle,
            BottleIndex = bottleIndex,
            GramsUsed = actualUsed,
            HistoryEvent = entry
        };
    }

    public static ResinFinishResult? FinishResinBottleAt(InventoryData data, Guid bottleId, int bottleIndex, DateTime? timestamp = null)
    {
        var bottle = data.ResinBottles.FirstOrDefault(b => b.Id == bottleId);
        if (bottle is null) return null;
        ResinBottleInventory.Normalize(bottle);
        if (bottleIndex < 0 || bottleIndex >= bottle.BottleRemainings.Count) return null;
        var remaining = bottle.BottleRemainings[bottleIndex];
        if (!ResinBottleInventory.FinishAt(bottle, bottleIndex)) return null;
        var entry = HistoryOperations.RecordResinFinished(data, bottle, remaining, bottleIndex, timestamp);
        return new ResinFinishResult
        {
            Bottle = bottle,
            BottleIndex = bottleIndex,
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
                    SameText(item.Diameter, spool.Diameter) &&
                    item.SpoolWeightGrams == spool.SpoolWeightGrams))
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
        foreach (var bottle in data.ResinBottles.Where(settings.IsLowStock).OrderBy(b => b.Brand).ThenBy(b => b.Type).ThenBy(b => b.Color))
        {
            if (data.ShoppingList.Any(item =>
                    IsResinCategory(item.Category) &&
                    SameText(item.Brand, bottle.Brand) &&
                    SameText(item.Type, bottle.Type) &&
                    SameText(item.Color, bottle.Color) &&
                    item.SpoolWeightGrams == bottle.BottleWeightGrams))
            {
                result.AlreadyOnList++;
                continue;
            }
            var item = new ShoppingItem
            {
                Category = "Resin",
                Brand = bottle.Brand,
                Type = bottle.Type,
                Color = bottle.Color,
                SpoolWeightGrams = bottle.BottleWeightGrams,
                Name = $"{bottle.Brand} {bottle.Type} · {bottle.Color}",
                Quantity = 1,
                PricePerSpool = bottle.PricePerBottle,
                PricePerUnit = 0m,
                Unit = "bottles",
                AddedAt = addedAt
            };
            data.ShoppingList.Add(item);
            result.Added.Add(item);
        }
        foreach (var nozzle in data.Nozzles.Where(settings.IsLowStock).OrderBy(n => n.PrinterBrand).ThenBy(n => n.System).ThenBy(n => n.Diameter))
        {
            if (data.ShoppingList.Any(item =>
                    IsNozzleCategory(item.Category) &&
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

    public static decimal SpoolRemainingValue(Spool spool)
    {
        if (spool.PricePerSpool <= 0m || spool.SpoolWeightGrams <= 0) return 0m;
        if (spool.SpoolRemainings is { Count: > 0 })
        {
            decimal value = 0m;
            foreach (var remaining in spool.SpoolRemainings)
            {
                var clamped = Math.Max(0, Math.Min(remaining, spool.SpoolWeightGrams));
                value += spool.PricePerSpool * clamped / spool.SpoolWeightGrams;
            }
            return value;
        }
        if (spool.Quantity <= 0) return 0m;
        var legacyRemaining = Math.Max(0, Math.Min(spool.RemainingGrams, spool.SpoolWeightGrams));
        return spool.PricePerSpool * legacyRemaining / spool.SpoolWeightGrams * spool.Quantity;
    }

    public static decimal ResinRemainingValue(ResinBottle bottle)
    {
        if (bottle.PricePerBottle <= 0m || bottle.BottleWeightGrams <= 0) return 0m;
        if (bottle.BottleRemainings is { Count: > 0 })
        {
            decimal value = 0m;
            foreach (var remaining in bottle.BottleRemainings)
            {
                var clamped = Math.Max(0, Math.Min(remaining, bottle.BottleWeightGrams));
                value += bottle.PricePerBottle * clamped / bottle.BottleWeightGrams;
            }
            return value;
        }
        if (bottle.Quantity <= 0) return 0m;
        var legacyRemaining = Math.Max(0, Math.Min(bottle.RemainingGrams, bottle.BottleWeightGrams));
        return bottle.PricePerBottle * legacyRemaining / bottle.BottleWeightGrams * bottle.Quantity;
    }

    public static decimal CalculateInventoryValue(InventoryData data)
    {
        decimal total = 0m;
        foreach (var spool in data.Spools.Where(s => s.Quantity > 0)) total += SpoolRemainingValue(spool);
        foreach (var bottle in data.ResinBottles.Where(b => b.Quantity > 0)) total += ResinRemainingValue(bottle);
        foreach (var nozzle in data.Nozzles.Where(n => n.Quantity > 0)) total += nozzle.PricePerUnit * nozzle.Quantity;
        return total;
    }

    public static decimal CalculateInventoryFullValue(InventoryData data)
    {
        decimal total = 0m;
        foreach (var spool in data.Spools.Where(s => s.Quantity > 0)) total += spool.PricePerSpool * spool.Quantity;
        foreach (var bottle in data.ResinBottles.Where(b => b.Quantity > 0)) total += bottle.PricePerBottle * bottle.Quantity;
        foreach (var nozzle in data.Nozzles.Where(n => n.Quantity > 0)) total += nozzle.PricePerUnit * nozzle.Quantity;
        return total;
    }

    public static decimal ShoppingItemUnitPrice(ShoppingItem item) =>
        IsFilamentCategory(item.Category) || IsResinCategory(item.Category) ? item.PricePerSpool : item.PricePerUnit;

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

    public static List<ResinBottle> SortResinBottles(IEnumerable<ResinBottle> source, int sortIndex) => sortIndex switch
    {
        1 => source.OrderBy(b => b.Type).ThenBy(b => b.Brand).ThenBy(b => b.Color).ToList(),
        2 => source.OrderByDescending(b => b.Quantity).ThenBy(b => b.Brand).ThenBy(b => b.Type).ToList(),
        3 => source.OrderBy(b => b.Quantity).ThenBy(b => b.Brand).ThenBy(b => b.Type).ToList(),
        4 => source.OrderByDescending(b => b.AddedAt ?? "", StringComparer.Ordinal).ThenBy(b => b.Brand).ThenBy(b => b.Type).ToList(),
        _ => source.OrderBy(b => b.Brand).ThenBy(b => b.Type).ThenBy(b => b.Color).ToList()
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
