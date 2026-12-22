using System;
using System.Collections.Generic;
using System.Linq;

namespace NiasWorkshop;

// Tracks one remaining-grams value per physical SLA resin bottle while keeping
// Quantity and RemainingGrams synchronized for legacy data and backups.
internal static class ResinBottleInventory
{
    public static int OpenRemaining(ResinBottle bottle) =>
        bottle.BottleRemainings is { Count: > 0 } ? bottle.BottleRemainings[0] : 0;

    public static void Normalize(ResinBottle bottle)
    {
        if (bottle.BottleRemainings is null) bottle.BottleRemainings = new List<int>();
        var weight = bottle.BottleWeightGrams > 0 ? bottle.BottleWeightGrams : 1000;
        if (bottle.BottleRemainings.Count == 0)
        {
            if (bottle.Quantity > 0)
            {
                var remaining = Math.Max(0, bottle.RemainingGrams);
                for (var i = 0; i < bottle.Quantity; i++) bottle.BottleRemainings.Add(remaining);
            }
        }
        else if (bottle.Quantity > bottle.BottleRemainings.Count)
        {
            for (var i = bottle.BottleRemainings.Count; i < bottle.Quantity; i++) bottle.BottleRemainings.Add(weight);
        }
        else if (bottle.Quantity < bottle.BottleRemainings.Count)
        {
            if (bottle.Quantity <= 0) bottle.BottleRemainings.Clear();
            else bottle.BottleRemainings.RemoveRange(bottle.Quantity, bottle.BottleRemainings.Count - bottle.Quantity);
        }
        Sync(bottle);
    }

    public static void Sync(ResinBottle bottle)
    {
        if (bottle.BottleRemainings is null) bottle.BottleRemainings = new List<int>();
        bottle.BottleRemainings = bottle.BottleRemainings.Select(r => Math.Max(0, r)).OrderBy(r => r).ToList();
        bottle.Quantity = bottle.BottleRemainings.Count;
        bottle.RemainingGrams = bottle.BottleRemainings.Count > 0 ? bottle.BottleRemainings[0] : 0;
    }

    public static void SetQuantity(ResinBottle bottle, int quantity)
    {
        Normalize(bottle);
        quantity = Math.Max(0, quantity);
        var weight = bottle.BottleWeightGrams > 0 ? bottle.BottleWeightGrams : 1000;
        if (quantity > bottle.BottleRemainings.Count)
        {
            for (var i = bottle.BottleRemainings.Count; i < quantity; i++) bottle.BottleRemainings.Add(weight);
        }
        else if (quantity < bottle.BottleRemainings.Count)
        {
            if (quantity <= 0) bottle.BottleRemainings.Clear();
            else bottle.BottleRemainings.RemoveRange(quantity, bottle.BottleRemainings.Count - quantity);
        }
        Sync(bottle);
    }

    public static void Consume(ResinBottle bottle, int bottleIndex, int grams)
    {
        Normalize(bottle);
        if (bottle.BottleRemainings.Count == 0 || grams <= 0) return;
        if (bottleIndex < 0 || bottleIndex >= bottle.BottleRemainings.Count) bottleIndex = 0;
        bottle.BottleRemainings[bottleIndex] = Math.Max(0, bottle.BottleRemainings[bottleIndex] - grams);
        Sync(bottle);
    }

    public static bool FinishOpen(ResinBottle bottle) => FinishAt(bottle, 0);

    public static bool FinishAt(ResinBottle bottle, int bottleIndex)
    {
        Normalize(bottle);
        if (bottleIndex < 0 || bottleIndex >= bottle.BottleRemainings.Count) return false;
        bottle.BottleRemainings.RemoveAt(bottleIndex);
        Sync(bottle);
        return true;
    }

    public static void ApplyExplicitEdit(ResinBottle bottle, IEnumerable<int> remainingGrams, int bottleWeightGrams)
    {
        Normalize(bottle);
        var weight = bottleWeightGrams > 0 ? bottleWeightGrams : 1000;
        bottle.BottleWeightGrams = weight;
        bottle.BottleRemainings = (remainingGrams ?? Enumerable.Empty<int>())
            .Select(grams => Math.Max(0, Math.Min(grams, weight)))
            .ToList();
        Sync(bottle);
    }

    public static void ApplyEdit(ResinBottle bottle, int quantity, int remainingInputGrams, int bottleWeightGrams)
    {
        Normalize(bottle);
        var oldList = bottle.BottleRemainings.ToList();
        var oldActive = oldList.Count > 0 ? oldList[0] : 0;
        var weight = bottleWeightGrams > 0 ? bottleWeightGrams : 1000;
        var active = Math.Max(0, Math.Min(remainingInputGrams, weight));
        quantity = Math.Max(0, quantity);
        List<int> result;
        if (oldList.Count == 0)
        {
            result = Enumerable.Repeat(active, quantity).ToList();
        }
        else
        {
            result = oldList.Select(r => Math.Min(Math.Max(0, r), weight)).ToList();
            if (remainingInputGrams != oldActive) result[0] = active;
            if (quantity > result.Count)
            {
                for (var i = result.Count; i < quantity; i++) result.Add(weight);
            }
            else if (quantity < result.Count)
            {
                if (quantity <= 0) result.Clear();
                else result.RemoveRange(quantity, result.Count - quantity);
            }
        }
        bottle.BottleWeightGrams = weight;
        bottle.BottleRemainings = result;
        Sync(bottle);
    }
}
