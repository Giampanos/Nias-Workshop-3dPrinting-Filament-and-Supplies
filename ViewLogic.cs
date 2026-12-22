using System.Collections.Generic;
using System.Linq;

namespace NiasWorkshop;

// Pure filtering and sorting used by the tab views. Kept UI-free so it can be
// covered by the console test harness.
internal static class ViewLogic
{
    public static List<Spool> FilterSpools(IEnumerable<Spool> source, string? search, int viewIndex, int sortIndex) =>
        InventoryOperations.SortSpools(
            source.Where(spool => MatchesSpoolView(spool, viewIndex))
                  .Where(spool => MatchesSpoolSearch(spool, search)),
            sortIndex);

    public static List<ResinBottle> FilterResinBottles(IEnumerable<ResinBottle> source, string? search, int viewIndex, int sortIndex) =>
        InventoryOperations.SortResinBottles(
            source.Where(bottle => MatchesResinView(bottle, viewIndex))
                  .Where(bottle => MatchesResinSearch(bottle, search)),
            sortIndex);

    public static List<NozzleStock> FilterNozzles(IEnumerable<NozzleStock> source, string? search, int viewIndex, int sortIndex) =>
        InventoryOperations.SortNozzles(
            source.Where(nozzle => MatchesNozzleView(nozzle, viewIndex))
                  .Where(nozzle => MatchesNozzleSearch(nozzle, search)),
            sortIndex);

    public static List<ShoppingItem> FilterShopping(IEnumerable<ShoppingItem> source, string? search, int sortIndex) =>
        InventoryOperations.SortShopping(
            source.Where(item => MatchesShoppingSearch(item, search)),
            sortIndex);

    public static bool MatchesSpoolSearch(Spool spool, string? search) =>
        InventoryOperations.MatchesSearch(search, spool.Brand, spool.Type, spool.Color, spool.Diameter, spool.Notes);

    public static bool MatchesResinSearch(ResinBottle bottle, string? search) =>
        InventoryOperations.MatchesSearch(search, bottle.Brand, bottle.Type, bottle.Color, bottle.Notes);

    public static bool MatchesNozzleSearch(NozzleStock nozzle, string? search) =>
        InventoryOperations.MatchesSearch(search, nozzle.PrinterBrand, nozzle.System, nozzle.Diameter, nozzle.Material, nozzle.Notes);

    public static bool MatchesShoppingSearch(ShoppingItem item, string? search) =>
        InventoryOperations.MatchesSearch(search, item.Name, item.Category, item.Brand, item.Type, item.Color, item.Diameter, item.Material, item.Notes);

    public static bool MatchesSpoolView(Spool spool, int viewIndex) => viewIndex switch
    {
        1 => spool.Quantity <= 0,
        2 => true,
        _ => spool.Quantity > 0
    };

    public static bool MatchesResinView(ResinBottle bottle, int viewIndex) => viewIndex switch
    {
        1 => bottle.Quantity <= 0,
        2 => true,
        _ => bottle.Quantity > 0
    };

    public static bool MatchesNozzleView(NozzleStock nozzle, int viewIndex) => viewIndex switch
    {
        1 => nozzle.Quantity <= 0,
        2 => true,
        _ => nozzle.Quantity > 0
    };

    public static string EmptyMessage(string noun, string? search, int viewIndex)
    {
        if (!string.IsNullOrWhiteSpace(search)) return $"No {noun} matches your search";
        if (viewIndex == 1) return $"No empty or used-up {noun}";
        return $"No {noun} in inventory";
    }
}
