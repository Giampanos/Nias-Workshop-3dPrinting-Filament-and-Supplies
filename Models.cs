using System;
using System.Collections.Generic;

namespace NiasWorkshop;

public sealed class InventoryData
{
    public int SchemaVersion { get; set; }
    public List<Spool> Spools { get; set; } = [];
    public List<ResinBottle> ResinBottles { get; set; } = [];
    public List<NozzleStock> Nozzles { get; set; } = [];
    public List<ShoppingItem> ShoppingList { get; set; } = [];
    public List<HistoryEvent> History { get; set; } = [];
    public HistoryTotals HistoryTotals { get; set; } = new();
}

internal static class InventoryMigrations
{
    public const int CurrentVersion = 2;

    // Snapshot format migration. Version 0 is every build up to 1.2 (no version
    // field); v1 adds the schema marker and relies on NormalizeTotals for totals;
    // v2 adds the resin bottle list (older snapshots simply load it empty).
    public static void Apply(InventoryData data)
    {
        if (data.SchemaVersion < 1) data.SchemaVersion = 1;
        if (data.SchemaVersion < 2) data.SchemaVersion = 2;
        data.SchemaVersion = CurrentVersion;
    }
}

public sealed class HistoryTotals
{
    public long TotalFilamentUsedGrams { get; set; }
    public long TotalResinUsedGrams { get; set; }
    public decimal TotalPurchaseSpend { get; set; }
    public int PurchaseCount { get; set; }
    public Dictionary<string, MonthHistoryTotals> Months { get; set; } = new();
}

public sealed class MonthHistoryTotals
{
    public long FilamentUsedGrams { get; set; }
    public int FilamentUseEvents { get; set; }
    public long ResinUsedGrams { get; set; }
    public int ResinUseEvents { get; set; }
    public decimal PurchaseSpend { get; set; }
    public int PurchaseEvents { get; set; }
}

public sealed class HistoryEvent
{
    public Guid Id { get; set; } = Guid.NewGuid();
    public string TimestampUtc { get; set; } = "";
    public string EventType { get; set; } = "";
    public string Category { get; set; } = "";
    public string Summary { get; set; } = "";
    public string Brand { get; set; } = "";
    public string Type { get; set; } = "";
    public string Color { get; set; } = "";
    public int Grams { get; set; }
    public int Quantity { get; set; }
    public decimal Amount { get; set; }
    public string Notes { get; set; } = "";
}

public sealed class ShoppingItem
{
    public Guid Id { get; set; } = Guid.NewGuid();
    public string Name { get; set; } = "";
    public string Category { get; set; } = "Filament";
    public string Brand { get; set; } = "";
    public string Type { get; set; } = "";
    public string Color { get; set; } = "";
    public string Diameter { get; set; } = "";
    public string Material { get; set; } = "";
    public int SpoolWeightGrams { get; set; } = 1000;
    public int Quantity { get; set; } = 1;
    public decimal PricePerSpool { get; set; }
    public decimal PricePerUnit { get; set; }
    public string Unit { get; set; } = "pcs";
    public string Notes { get; set; } = "";
    public string AddedAt { get; set; } = "";
}

public sealed class Spool
{
    public Guid Id { get; set; } = Guid.NewGuid();
    public string Brand { get; set; } = "";
    public string Type { get; set; } = "";
    public string Color { get; set; } = "";
    public string Diameter { get; set; } = "1.75 mm";
    public int SpoolWeightGrams { get; set; } = 1000;
    public int Quantity { get; set; } = 1;
    public int RemainingGrams { get; set; } = 1000;
    public List<int> SpoolRemainings { get; set; } = new();
    public decimal PricePerSpool { get; set; }
    public string Notes { get; set; } = "";
    public string AddedAt { get; set; } = "";
}

public sealed class ResinBottle
{
    public Guid Id { get; set; } = Guid.NewGuid();
    public string Brand { get; set; } = "";
    public string Type { get; set; } = "";
    public string Color { get; set; } = "";
    public int BottleWeightGrams { get; set; } = 1000;
    public int Quantity { get; set; } = 1;
    public int RemainingGrams { get; set; } = 1000;
    public List<int> BottleRemainings { get; set; } = new();
    public decimal PricePerBottle { get; set; }
    public string Notes { get; set; } = "";
    public string AddedAt { get; set; } = "";
}

public sealed class NozzleStock
{
    public Guid Id { get; set; } = Guid.NewGuid();
    public string PrinterBrand { get; set; } = "";
    public string System { get; set; } = "";
    public string Diameter { get; set; } = "0.4 mm";
    public string Material { get; set; } = "Brass";
    public int Quantity { get; set; } = 1;
    public decimal PricePerUnit { get; set; }
    public string Notes { get; set; } = "";
    public string AddedAt { get; set; } = "";
}
