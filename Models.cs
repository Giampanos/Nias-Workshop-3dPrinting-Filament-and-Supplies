using System;
using System.Collections.Generic;

namespace NiasWorkshop;

public sealed class InventoryData
{
    public List<Spool> Spools { get; set; } = [];
    public List<NozzleStock> Nozzles { get; set; } = [];
    public List<ShoppingItem> ShoppingList { get; set; } = [];
    public List<HistoryEvent> History { get; set; } = [];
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
