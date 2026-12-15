using System;
using System.Collections.Generic;
using System.Linq;

namespace NiasWorkshop;

// Tracks one remaining-grams value per physical spool while keeping Quantity and
// RemainingGrams synchronized for legacy data and older backups.
internal static class SpoolInventory
{
    public static int OpenRemaining(Spool spool) =>
        spool.SpoolRemainings is { Count: > 0 } ? spool.SpoolRemainings[0] : 0;

    public static void Normalize(Spool spool)
    {
        if (spool.SpoolRemainings is null) spool.SpoolRemainings = new List<int>();
        var weight = spool.SpoolWeightGrams > 0 ? spool.SpoolWeightGrams : 1000;
        if (spool.SpoolRemainings.Count == 0)
        {
            if (spool.Quantity > 0)
            {
                var remaining = Math.Max(0, spool.RemainingGrams);
                for (var i = 0; i < spool.Quantity; i++) spool.SpoolRemainings.Add(remaining);
            }
        }
        else if (spool.Quantity > spool.SpoolRemainings.Count)
        {
            for (var i = spool.SpoolRemainings.Count; i < spool.Quantity; i++) spool.SpoolRemainings.Add(weight);
        }
        else if (spool.Quantity < spool.SpoolRemainings.Count)
        {
            if (spool.Quantity <= 0) spool.SpoolRemainings.Clear();
            else spool.SpoolRemainings.RemoveRange(spool.Quantity, spool.SpoolRemainings.Count - spool.Quantity);
        }
        Sync(spool);
    }

    public static void Sync(Spool spool)
    {
        if (spool.SpoolRemainings is null) spool.SpoolRemainings = new List<int>();
        spool.SpoolRemainings = spool.SpoolRemainings.Select(r => Math.Max(0, r)).OrderBy(r => r).ToList();
        spool.Quantity = spool.SpoolRemainings.Count;
        spool.RemainingGrams = spool.SpoolRemainings.Count > 0 ? spool.SpoolRemainings[0] : 0;
    }

    public static void SetQuantity(Spool spool, int quantity)
    {
        Normalize(spool);
        quantity = Math.Max(0, quantity);
        var weight = spool.SpoolWeightGrams > 0 ? spool.SpoolWeightGrams : 1000;
        if (quantity > spool.SpoolRemainings.Count)
        {
            for (var i = spool.SpoolRemainings.Count; i < quantity; i++) spool.SpoolRemainings.Add(weight);
        }
        else if (quantity < spool.SpoolRemainings.Count)
        {
            if (quantity <= 0) spool.SpoolRemainings.Clear();
            else spool.SpoolRemainings.RemoveRange(quantity, spool.SpoolRemainings.Count - quantity);
        }
        Sync(spool);
    }

    public static void Consume(Spool spool, int spoolIndex, int grams)
    {
        Normalize(spool);
        if (spool.SpoolRemainings.Count == 0 || grams <= 0) return;
        if (spoolIndex < 0 || spoolIndex >= spool.SpoolRemainings.Count) spoolIndex = 0;
        spool.SpoolRemainings[spoolIndex] = Math.Max(0, spool.SpoolRemainings[spoolIndex] - grams);
        Sync(spool);
    }

    public static bool FinishOpen(Spool spool) => FinishAt(spool, 0);

    public static bool FinishAt(Spool spool, int spoolIndex)
    {
        Normalize(spool);
        if (spoolIndex < 0 || spoolIndex >= spool.SpoolRemainings.Count) return false;
        spool.SpoolRemainings.RemoveAt(spoolIndex);
        Sync(spool);
        return true;
    }

    public static void ApplyExplicitEdit(Spool spool, IEnumerable<int> remainingGrams, int spoolWeightGrams)
    {
        Normalize(spool);
        var weight = spoolWeightGrams > 0 ? spoolWeightGrams : 1000;
        spool.SpoolWeightGrams = weight;
        spool.SpoolRemainings = (remainingGrams ?? Enumerable.Empty<int>())
            .Select(grams => Math.Max(0, Math.Min(grams, weight)))
            .ToList();
        Sync(spool);
    }

    public static void ApplyEdit(Spool spool, int quantity, int remainingInputGrams, int spoolWeightGrams)
    {
        Normalize(spool);
        var oldList = spool.SpoolRemainings.ToList();
        var oldActive = oldList.Count > 0 ? oldList[0] : 0;
        var weight = spoolWeightGrams > 0 ? spoolWeightGrams : 1000;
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
        spool.SpoolWeightGrams = weight;
        spool.SpoolRemainings = result;
        Sync(spool);
    }
}
