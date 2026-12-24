using System;
using System.Collections.Generic;
using System.Linq;
using System.Windows.Forms;

namespace NiasWorkshop;

public sealed partial class MainForm
{
    private void AddForActiveTab()
    {
        if (mainTabs.SelectedTab == historyPage || mainTabs.SelectedTab == backupSyncPage || mainTabs.SelectedTab == aboutPage) return;
        if (mainTabs.SelectedTab == resinPage) AddResin();
        else if (mainTabs.SelectedTab == nozzlePage) AddNozzle();
        else if (mainTabs.SelectedTab == shoppingPage) AddShoppingItem();
        else AddSpool();
    }

    private void AddSpool(Spool? existing = null)
    {
        using var form = new SpoolEditForm(existing);
        if (form.ShowDialog(this) != DialogResult.OK) return;
        var updated = new Spool
        {
            Id = existing?.Id ?? Guid.NewGuid(),
            Brand = form.BrandValue,
            Type = form.TypeValue,
            Color = form.ColorValue,
            Diameter = form.DiameterValue,
            PricePerSpool = form.PricePerSpool,
            Notes = form.NotesValue,
            AddedAt = existing is null ? DateTime.UtcNow.ToString("O") : (existing.AddedAt ?? "")
        };
        SpoolInventory.ApplyExplicitEdit(updated, form.SpoolRemainings, form.SpoolWeightGrams);
        if (existing is null)
        {
            var duplicate = InventoryOperations.FindDuplicateSpool(data, updated);
            var label = "add filament";
            Action mutation;
            if (duplicate is not null)
            {
                var choice = MessageBox.Show(this,
                    $"A matching filament already exists:\n\n{duplicate.Brand} {duplicate.Type} · {duplicate.Color} · {duplicate.Diameter} · {duplicate.SpoolWeightGrams:N0} g\nQuantity in stock: {duplicate.Quantity}\n\n" +
                    "Yes = Merge into existing (add spools)\nNo = Add as a separate entry\nCancel = Go back",
                    "Possible duplicate", MessageBoxButtons.YesNoCancel, MessageBoxIcon.Question, MessageBoxDefaultButton.Button1);
                if (choice == DialogResult.Cancel) return;
                if (choice == DialogResult.Yes)
                {
                    label = "merge filament";
                    mutation = () =>
                    {
                        InventoryOperations.MergeSpool(duplicate, updated);
                        HistoryOperations.RecordChange(data, HistoryOperations.TypeEdited, "Filament",
                            $"Merged {updated.Brand} {updated.Type} · {updated.Color} (+{updated.Quantity} spool{(updated.Quantity == 1 ? "" : "s")})");
                    };
                }
                else
                {
                    mutation = () =>
                    {
                        data.Spools.Add(updated);
                        HistoryOperations.RecordChange(data, HistoryOperations.TypeAdded, "Filament",
                            $"Added {updated.Brand} {updated.Type} · {updated.Color} ({updated.Quantity} spool{(updated.Quantity == 1 ? "" : "s")})");
                    };
                }
            }
            else
            {
                mutation = () =>
                {
                    data.Spools.Add(updated);
                    HistoryOperations.RecordChange(data, HistoryOperations.TypeAdded, "Filament",
                        $"Added {updated.Brand} {updated.Type} · {updated.Color} ({updated.Quantity} spool{(updated.Quantity == 1 ? "" : "s")})");
                };
            }
            if (!CommitWithUndo(label, mutation)) return;
        }
        else
        {
            var oldLabel = $"{existing!.Brand} {existing.Type} · {existing.Color}";
            var newLabel = $"{updated.Brand} {updated.Type} · {updated.Color}";
            if (!CommitWithUndo("edit filament", () =>
                {
                    data.Spools[data.Spools.FindIndex(s => s.Id == existing.Id)] = updated;
                    HistoryOperations.RecordChange(data, HistoryOperations.TypeEdited, "Filament",
                        oldLabel == newLabel
                            ? $"Edited filament {newLabel} ({updated.Quantity} spool{(updated.Quantity == 1 ? "" : "s")})"
                            : $"Edited filament {oldLabel} → {newLabel}");
                })) return;
        }
        RefreshFilamentViews();
    }

    private void EditSpool(Spool spool) => AddSpool(spool);

    private void DeleteSpool(Spool spool)
    {
        if (MessageBox.Show(this, $"Delete {spool.Brand} {spool.Type} · {spool.Color} from inventory?", "Delete filament",
                MessageBoxButtons.YesNo, MessageBoxIcon.Warning) != DialogResult.Yes) return;
        if (!CommitWithUndo("delete filament", () =>
            {
                data.Spools.RemoveAll(s => s.Id == spool.Id);
                HistoryOperations.RecordChange(data, HistoryOperations.TypeDeleted, "Filament",
                    $"Deleted {spool.Brand} {spool.Type} · {spool.Color} ({spool.Quantity} spool{(spool.Quantity == 1 ? "" : "s")})");
            })) return;
        RefreshFilamentViews();
    }

    private void UpdateSpoolQuantity(Spool spool, int quantity)
    {
        var stored = data.Spools.FirstOrDefault(s => s.Id == spool.Id);
        if (stored is null) return;
        if (!CommitWithUndo("change filament quantity", () => SpoolInventory.SetQuantity(stored, quantity))) return;
        SyncQuantityDropdowns($"spool:{spool.Id}", stored.Quantity);
        RefreshFilamentViews();
    }

    private void AddResin(ResinBottle? existing = null)
    {
        using var form = new ResinEditForm(existing);
        if (form.ShowDialog(this) != DialogResult.OK) return;
        var updated = new ResinBottle
        {
            Id = existing?.Id ?? Guid.NewGuid(),
            Brand = form.BrandValue,
            Type = form.TypeValue,
            Color = form.ColorValue,
            PricePerBottle = form.PricePerBottle,
            Notes = form.NotesValue,
            AddedAt = existing is null ? DateTime.UtcNow.ToString("O") : (existing.AddedAt ?? "")
        };
        ResinBottleInventory.ApplyExplicitEdit(updated, form.BottleRemainings, form.BottleWeightGrams);
        if (existing is null)
        {
            var duplicate = InventoryOperations.FindDuplicateResinBottle(data, updated);
            var label = "add resin";
            Action mutation;
            if (duplicate is not null)
            {
                var choice = MessageBox.Show(this,
                    $"A matching resin already exists:\n\n{duplicate.Brand} {duplicate.Type} · {duplicate.Color} · {duplicate.BottleWeightGrams:N0} g\nQuantity in stock: {duplicate.Quantity}\n\n" +
                    "Yes = Merge into existing (add bottles)\nNo = Add as a separate entry\nCancel = Go back",
                    "Possible duplicate", MessageBoxButtons.YesNoCancel, MessageBoxIcon.Question, MessageBoxDefaultButton.Button1);
                if (choice == DialogResult.Cancel) return;
                if (choice == DialogResult.Yes)
                {
                    label = "merge resin";
                    mutation = () =>
                    {
                        InventoryOperations.MergeResinBottle(duplicate, updated);
                        HistoryOperations.RecordChange(data, HistoryOperations.TypeEdited, "Resin",
                            $"Merged {updated.Brand} {updated.Type} · {updated.Color} (+{updated.Quantity} bottle{(updated.Quantity == 1 ? "" : "s")})");
                    };
                }
                else
                {
                    mutation = () =>
                    {
                        data.ResinBottles.Add(updated);
                        HistoryOperations.RecordChange(data, HistoryOperations.TypeAdded, "Resin",
                            $"Added {updated.Brand} {updated.Type} · {updated.Color} ({updated.Quantity} bottle{(updated.Quantity == 1 ? "" : "s")})");
                    };
                }
            }
            else
            {
                mutation = () =>
                {
                    data.ResinBottles.Add(updated);
                    HistoryOperations.RecordChange(data, HistoryOperations.TypeAdded, "Resin",
                        $"Added {updated.Brand} {updated.Type} · {updated.Color} ({updated.Quantity} bottle{(updated.Quantity == 1 ? "" : "s")})");
                };
            }
            if (!CommitWithUndo(label, mutation)) return;
        }
        else
        {
            var oldLabel = $"{existing!.Brand} {existing.Type} · {existing.Color}";
            var newLabel = $"{updated.Brand} {updated.Type} · {updated.Color}";
            if (!CommitWithUndo("edit resin", () =>
                {
                    data.ResinBottles[data.ResinBottles.FindIndex(b => b.Id == existing.Id)] = updated;
                    HistoryOperations.RecordChange(data, HistoryOperations.TypeEdited, "Resin",
                        oldLabel == newLabel
                            ? $"Edited resin {newLabel} ({updated.Quantity} bottle{(updated.Quantity == 1 ? "" : "s")})"
                            : $"Edited resin {oldLabel} → {newLabel}");
                })) return;
        }
        RefreshResinViews();
    }

    private void EditResin(ResinBottle bottle) => AddResin(bottle);

    private void DeleteResin(ResinBottle bottle)
    {
        if (MessageBox.Show(this, $"Delete {bottle.Brand} {bottle.Type} · {bottle.Color} from inventory?", "Delete resin",
                MessageBoxButtons.YesNo, MessageBoxIcon.Warning) != DialogResult.Yes) return;
        if (!CommitWithUndo("delete resin", () =>
            {
                data.ResinBottles.RemoveAll(b => b.Id == bottle.Id);
                HistoryOperations.RecordChange(data, HistoryOperations.TypeDeleted, "Resin",
                    $"Deleted {bottle.Brand} {bottle.Type} · {bottle.Color} ({bottle.Quantity} bottle{(bottle.Quantity == 1 ? "" : "s")})");
            })) return;
        RefreshResinViews();
    }

    private void UpdateResinQuantity(ResinBottle bottle, int quantity)
    {
        var stored = data.ResinBottles.FirstOrDefault(b => b.Id == bottle.Id);
        if (stored is null) return;
        if (!CommitWithUndo("change resin quantity", () => ResinBottleInventory.SetQuantity(stored, quantity))) return;
        SyncQuantityDropdowns($"resin:{bottle.Id}", stored.Quantity);
        RefreshResinViews();
    }

    internal static void RebuildNozzleSystemSuggestions(ComboBox printerBrand, ComboBox nozzleSystem)
    {
        var brand = printerBrand.Text.Trim();
        // Custom brands remain free text; only known printer brands replace the list.
        if (!ReferenceCatalog.PrinterBrands.Contains(brand, StringComparer.OrdinalIgnoreCase)) return;
        var available = ReferenceCatalog.NozzleSystemsForBrand(brand);
        var current = nozzleSystem.Text.Trim();
        var keep = available.Contains(current, StringComparer.OrdinalIgnoreCase)
            ? current
            : ReferenceCatalog.DefaultNozzleSystemForBrand(brand);
        nozzleSystem.BeginUpdate();
        try
        {
            nozzleSystem.Items.Clear();
            nozzleSystem.Items.AddRange(available.Cast<object>().ToArray());
            nozzleSystem.Text = keep;
            Theme.ClearSelection(nozzleSystem);
        }
        finally
        {
            nozzleSystem.EndUpdate();
        }
    }

    private void AddNozzle(NozzleStock? existing = null)
    {
        using var form = new EntryForm(existing is null ? "Add nozzle inventory" : "Edit nozzle");
        var printerBrand = existing?.PrinterBrand ?? "Bambu Lab";
        var brandCombo = form.AddEditableCombo("Printer brand", ReferenceCatalog.PrinterBrands, printerBrand);
        var nozzleSystem = existing?.System ?? ReferenceCatalog.DefaultNozzleSystemForBrand(printerBrand);
        var systemCombo = form.AddEditableCombo("Nozzle system", ReferenceCatalog.NozzleSystemsForBrand(printerBrand), nozzleSystem);
        brandCombo.TextChanged += (_, _) => RebuildNozzleSystemSuggestions(brandCombo, systemCombo);
        form.AddEditableCombo("Diameter", ReferenceCatalog.NozzleDiameters, existing?.Diameter ?? "0.4 mm");
        form.AddEditableCombo("Material", ReferenceCatalog.NozzleMaterials, existing?.Material ?? "Brass");
        form.AddNumber("Quantity", existing?.Quantity ?? 1, 0, 100000);
        form.AddMoney("Price per nozzle", existing?.PricePerUnit ?? 0m, 0m, 1000000m);
        form.AddText("Notes", existing?.Notes ?? "");
        if (form.ShowDialog(this) != DialogResult.OK) return;
        var updated = new NozzleStock
        {
            Id = existing?.Id ?? Guid.NewGuid(),
            PrinterBrand = form.Value("Printer brand"),
            System = form.Value("Nozzle system"),
            Diameter = form.Value("Diameter"),
            Material = form.Value("Material"),
            Quantity = form.Number("Quantity"),
            PricePerUnit = form.Money("Price per nozzle"),
            Notes = form.Value("Notes"),
            AddedAt = existing is null ? DateTime.UtcNow.ToString("O") : (existing.AddedAt ?? "")
        };
        if (existing is null)
        {
            var duplicate = InventoryOperations.FindDuplicateNozzle(data, updated);
            var label = "add nozzle";
            Action mutation;
            if (duplicate is not null)
            {
                var choice = MessageBox.Show(this,
                    $"A matching nozzle already exists:\n\n{duplicate.PrinterBrand} {duplicate.System} · {duplicate.Diameter} · {duplicate.Material}\nQuantity in stock: {duplicate.Quantity}\n\n" +
                    "Yes = Merge into existing (add quantity)\nNo = Add as a separate entry\nCancel = Go back",
                    "Possible duplicate", MessageBoxButtons.YesNoCancel, MessageBoxIcon.Question, MessageBoxDefaultButton.Button1);
                if (choice == DialogResult.Cancel) return;
                if (choice == DialogResult.Yes)
                {
                    label = "merge nozzle";
                    mutation = () =>
                    {
                        InventoryOperations.MergeNozzle(duplicate, updated);
                        HistoryOperations.RecordChange(data, HistoryOperations.TypeEdited, "Nozzle",
                            $"Merged {updated.PrinterBrand} {updated.System} · {updated.Diameter} {updated.Material} (+{updated.Quantity})");
                    };
                }
                else
                {
                    mutation = () =>
                    {
                        data.Nozzles.Add(updated);
                        HistoryOperations.RecordChange(data, HistoryOperations.TypeAdded, "Nozzle",
                            $"Added {updated.PrinterBrand} {updated.System} · {updated.Diameter} {updated.Material} (qty {updated.Quantity})");
                    };
                }
            }
            else
            {
                mutation = () =>
                {
                    data.Nozzles.Add(updated);
                    HistoryOperations.RecordChange(data, HistoryOperations.TypeAdded, "Nozzle",
                        $"Added {updated.PrinterBrand} {updated.System} · {updated.Diameter} {updated.Material} (qty {updated.Quantity})");
                };
            }
            if (!CommitWithUndo(label, mutation)) return;
        }
        else
        {
            var oldLabel = $"{existing!.PrinterBrand} {existing.System} · {existing.Diameter} {existing.Material}";
            var newLabel = $"{updated.PrinterBrand} {updated.System} · {updated.Diameter} {updated.Material}";
            if (!CommitWithUndo("edit nozzle", () =>
                {
                    data.Nozzles[data.Nozzles.FindIndex(n => n.Id == existing.Id)] = updated;
                    HistoryOperations.RecordChange(data, HistoryOperations.TypeEdited, "Nozzle",
                        oldLabel == newLabel
                            ? $"Edited nozzle {newLabel} (qty {updated.Quantity})"
                            : $"Edited nozzle {oldLabel} → {newLabel}");
                })) return;
        }
        RefreshNozzleViews();
    }

    private void EditNozzle(NozzleStock nozzle) => AddNozzle(nozzle);

    private void DeleteNozzle(NozzleStock nozzle)
    {
        if (MessageBox.Show(this, $"Delete {nozzle.PrinterBrand} {nozzle.System} {nozzle.Diameter} from inventory?", "Delete nozzle",
                MessageBoxButtons.YesNo, MessageBoxIcon.Warning) != DialogResult.Yes) return;
        if (!CommitWithUndo("delete nozzle", () =>
            {
                data.Nozzles.RemoveAll(n => n.Id == nozzle.Id);
                HistoryOperations.RecordChange(data, HistoryOperations.TypeDeleted, "Nozzle",
                    $"Deleted {nozzle.PrinterBrand} {nozzle.System} · {nozzle.Diameter} {nozzle.Material} (qty {nozzle.Quantity})");
            })) return;
        RefreshNozzleViews();
    }

    private void UpdateNozzleQuantity(NozzleStock nozzle, int quantity)
    {
        var stored = data.Nozzles.FirstOrDefault(n => n.Id == nozzle.Id);
        if (stored is null) return;
        if (!CommitWithUndo("change nozzle quantity", () => stored.Quantity = quantity)) return;
        SyncQuantityDropdowns($"nozzle:{nozzle.Id}", quantity);
        RefreshNozzleViews();
    }

    private void AddShoppingItem(ShoppingItem? existing = null)
    {
        using var form = new EntryForm(existing is null ? "Add shopping-list item" : "Edit shopping-list item");
        var category = form.AddCombo("Item type", ["Filament", "Resin", "Nozzle"], InventoryOperations.IsResinCategory(existing?.Category) ? "Resin" : InventoryOperations.IsNozzleCategory(existing?.Category) ? "Nozzle" : "Filament");

        var brand = form.AddEditableCombo("Filament brand", ReferenceCatalog.FilamentBrands, existing?.Category == "Filament" ? existing.Brand : "Bambu Lab");
        var filamentTypes = ReferenceCatalog.TypesForBrand(existing?.Category == "Filament" ? existing.Brand : "Bambu Lab").ToList();
        if (existing is not null && !string.IsNullOrWhiteSpace(existing.Type) && !filamentTypes.Contains(existing.Type, StringComparer.OrdinalIgnoreCase)) filamentTypes.Add(existing.Type);
        var filamentType = form.AddEditableCombo("Filament type", filamentTypes, existing?.Category == "Filament" ? existing.Type : "PLA Basic");
        var colors = ReferenceCatalog.ColorsForBrand(existing?.Category == "Filament" ? existing.Brand : "Bambu Lab").ToList();
        if (existing is not null && !string.IsNullOrWhiteSpace(existing.Color) && !colors.Contains(existing.Color, StringComparer.OrdinalIgnoreCase)) colors.Add(existing.Color);
        var color = form.AddEditableCombo("Filament color", colors, existing?.Category == "Filament" ? existing.Color : "Black");
        form.AddEditableCombo("Filament diameter", ["1.75 mm", "2.85 mm", "3.00 mm"], existing?.Category == "Filament" ? existing.Diameter : "1.75 mm");
        form.AddNumber("Spool weight (grams)", existing?.Category == "Filament" ? existing.SpoolWeightGrams : 1000, 1, 100000);
        form.AddMoney("Price per spool", existing?.Category == "Filament" ? existing.PricePerSpool : 0m, 0m, 1000000m);

        var resinBrand = form.AddEditableCombo("Resin brand", ReferenceCatalog.ResinBrands, existing?.Category == "Resin" ? existing.Brand : "Elegoo");
        var resinTypes = ReferenceCatalog.TypesForResinBrand(existing?.Category == "Resin" ? existing.Brand : "Elegoo").ToList();
        if (existing is not null && existing.Category == "Resin" && !string.IsNullOrWhiteSpace(existing.Type) && !resinTypes.Contains(existing.Type, StringComparer.OrdinalIgnoreCase)) resinTypes.Add(existing.Type);
        var resinType = form.AddEditableCombo("Resin type", resinTypes, existing?.Category == "Resin" ? existing.Type : ReferenceCatalog.DefaultResinTypeForBrand("Elegoo"));
        var resinColors = ReferenceCatalog.ResinColorsForBrand(existing?.Category == "Resin" ? existing.Brand : "Elegoo").ToList();
        if (existing is not null && existing.Category == "Resin" && !string.IsNullOrWhiteSpace(existing.Color) && !resinColors.Contains(existing.Color, StringComparer.OrdinalIgnoreCase)) resinColors.Add(existing.Color);
        var resinColor = form.AddEditableCombo("Resin color", resinColors, existing?.Category == "Resin" ? existing.Color : "Gray");
        form.AddNumber("Bottle weight (grams)", existing?.Category == "Resin" ? existing.SpoolWeightGrams : 1000, 1, 100000);
        form.AddMoney("Price per bottle", existing?.Category == "Resin" ? existing.PricePerSpool : 0m, 0m, 1000000m);

        var shoppingPrinterBrand = existing?.Category == "Nozzle" ? existing.Brand : "Bambu Lab";
        var printerBrand = form.AddEditableCombo("Printer brand", ReferenceCatalog.PrinterBrands, shoppingPrinterBrand);
        var shoppingNozzleSystem = existing?.Category == "Nozzle" && !string.IsNullOrWhiteSpace(existing.Type)
            ? existing.Type
            : ReferenceCatalog.DefaultNozzleSystemForBrand(shoppingPrinterBrand);
        var nozzleSystem = form.AddEditableCombo("Nozzle system", ReferenceCatalog.NozzleSystemsForBrand(shoppingPrinterBrand), shoppingNozzleSystem);
        form.AddEditableCombo("Nozzle diameter", ReferenceCatalog.NozzleDiameters, existing?.Category == "Nozzle" ? existing.Diameter : "0.4 mm");
        form.AddEditableCombo("Nozzle material", ReferenceCatalog.NozzleMaterials, existing?.Category == "Nozzle" ? existing.Material : "Brass");
        form.AddMoney("Price per nozzle", existing?.Category == "Nozzle" ? existing.PricePerUnit : 0m, 0m, 1000000m);

        form.AddNumber("Quantity needed", existing?.Quantity ?? 1, 1, 100000);
        form.AddText("Notes", existing?.Notes ?? "");

        printerBrand.TextChanged += (_, _) => RebuildNozzleSystemSuggestions(printerBrand, nozzleSystem);

        var filamentFields = new[] { "Filament brand", "Filament type", "Filament color", "Filament diameter", "Spool weight (grams)", "Price per spool" };
        var resinFields = new[] { "Resin brand", "Resin type", "Resin color", "Bottle weight (grams)", "Price per bottle" };
        var nozzleFields = new[] { "Printer brand", "Nozzle system", "Nozzle diameter", "Nozzle material", "Price per nozzle" };
        void SetShoppingFields()
        {
            var isFilament = InventoryOperations.IsFilamentCategory(category.Text);
            var isResin = InventoryOperations.IsResinCategory(category.Text);
            var isNozzle = InventoryOperations.IsNozzleCategory(category.Text);
            foreach (var field in filamentFields) form.SetFieldVisible(field, isFilament);
            foreach (var field in resinFields) form.SetFieldVisible(field, isResin);
            foreach (var field in nozzleFields) form.SetFieldVisible(field, isNozzle);
        }
        category.TextChanged += (_, _) => SetShoppingFields();
        SetShoppingFields();

        resinBrand.TextChanged += (_, _) =>
        {
            if (!ReferenceCatalog.ResinBrands.Contains(resinBrand.Text, StringComparer.OrdinalIgnoreCase) &&
                !string.Equals(resinBrand.Text, "Other", StringComparison.OrdinalIgnoreCase)) return;
            var availableTypes = ReferenceCatalog.TypesForResinBrand(resinBrand.Text);
            var keepType = availableTypes.Contains(resinType.Text, StringComparer.OrdinalIgnoreCase) ? resinType.Text : ReferenceCatalog.DefaultResinTypeForBrand(resinBrand.Text);
            resinType.BeginUpdate();
            resinType.Items.Clear();
            resinType.Items.AddRange(availableTypes.Cast<object>().ToArray());
            resinType.Text = keepType;
            Theme.ClearSelection(resinType);
            resinType.EndUpdate();

            var availableColors = ReferenceCatalog.ResinColorsForBrand(resinBrand.Text);
            var keepColor = availableColors.Contains(resinColor.Text, StringComparer.OrdinalIgnoreCase) ? resinColor.Text : availableColors[0];
            resinColor.BeginUpdate();
            resinColor.Items.Clear();
            resinColor.Items.AddRange(availableColors.Cast<object>().ToArray());
            resinColor.Text = keepColor;
            Theme.ClearSelection(resinColor);
            resinColor.EndUpdate();
        };

        brand.TextChanged += (_, _) =>
        {
            // Avoid rebuilding the type and color lists on every keystroke.
            if (!ReferenceCatalog.FilamentBrands.Contains(brand.Text, StringComparer.OrdinalIgnoreCase) &&
                !string.Equals(brand.Text, "Other", StringComparison.OrdinalIgnoreCase)) return;
            var availableTypes = ReferenceCatalog.TypesForBrand(brand.Text);
            var keepType = availableTypes.Contains(filamentType.Text, StringComparer.OrdinalIgnoreCase) ? filamentType.Text : ReferenceCatalog.DefaultTypeForBrand(brand.Text);
            filamentType.BeginUpdate();
            filamentType.Items.Clear();
            filamentType.Items.AddRange(availableTypes.Cast<object>().ToArray());
            filamentType.Text = keepType;
            Theme.ClearSelection(filamentType);
            filamentType.EndUpdate();

            var availableColors = ReferenceCatalog.ColorsForBrand(brand.Text);
            var keepColor = availableColors.Contains(color.Text, StringComparer.OrdinalIgnoreCase) ? color.Text : availableColors[0];
            color.BeginUpdate();
            color.Items.Clear();
            color.Items.AddRange(availableColors.Cast<object>().ToArray());
            color.Text = keepColor;
            Theme.ClearSelection(color);
            color.EndUpdate();
        };
        if (form.ShowDialog(this) != DialogResult.OK) return;
        var isFilament = InventoryOperations.IsFilamentCategory(category.Text);
        var isResin = !isFilament && InventoryOperations.IsResinCategory(category.Text);
        string itemBrand, itemType, itemColor, diameter, material, name, unit;
        int spoolWeightGrams;
        decimal pricePerSpool, pricePerUnit;
        if (isFilament)
        {
            itemBrand = form.Value("Filament brand");
            itemType = form.Value("Filament type");
            itemColor = form.Value("Filament color");
            diameter = form.Value("Filament diameter");
            material = "";
            spoolWeightGrams = form.Number("Spool weight (grams)");
            pricePerSpool = form.Money("Price per spool");
            pricePerUnit = 0m;
            unit = "spools";
            name = $"{itemBrand} {itemType} · {itemColor}";
        }
        else if (isResin)
        {
            itemBrand = form.Value("Resin brand");
            itemType = form.Value("Resin type");
            itemColor = form.Value("Resin color");
            diameter = "";
            material = "";
            spoolWeightGrams = form.Number("Bottle weight (grams)");
            pricePerSpool = form.Money("Price per bottle");
            pricePerUnit = 0m;
            unit = "bottles";
            name = $"{itemBrand} {itemType} · {itemColor}";
        }
        else
        {
            itemBrand = form.Value("Printer brand");
            itemType = form.Value("Nozzle system");
            itemColor = "";
            diameter = form.Value("Nozzle diameter");
            material = form.Value("Nozzle material");
            spoolWeightGrams = 0;
            pricePerSpool = 0m;
            pricePerUnit = form.Money("Price per nozzle");
            unit = "pcs";
            name = $"{itemBrand} {itemType} · {diameter} {material}";
        }
        var updated = new ShoppingItem
        {
            Id = existing?.Id ?? Guid.NewGuid(),
            Category = isFilament ? "Filament" : isResin ? "Resin" : "Nozzle",
            Brand = itemBrand,
            Type = itemType,
            Color = itemColor,
            Diameter = diameter,
            Material = material,
            SpoolWeightGrams = spoolWeightGrams,
            Name = name,
            Quantity = form.Number("Quantity needed"),
            PricePerSpool = pricePerSpool,
            PricePerUnit = pricePerUnit,
            Unit = unit,
            Notes = form.Value("Notes"),
            AddedAt = existing is null ? DateTime.UtcNow.ToString("O") : (existing.AddedAt ?? "")
        };
        if (existing is null)
        {
            if (!CommitWithUndo("add shopping item", () =>
                {
                    data.ShoppingList.Add(updated);
                    HistoryOperations.RecordChange(data, HistoryOperations.TypeAdded, "Shopping",
                        $"Added to shopping list: {updated.Name} ({updated.Quantity} {updated.Unit})");
                })) return;
        }
        else
        {
            var oldLabel = existing.Name;
            if (!CommitWithUndo("edit shopping item", () =>
                {
                    data.ShoppingList[data.ShoppingList.FindIndex(s => s.Id == existing.Id)] = updated;
                    HistoryOperations.RecordChange(data, HistoryOperations.TypeEdited, "Shopping",
                        oldLabel == updated.Name
                            ? $"Edited shopping item: {updated.Name} ({updated.Quantity} {updated.Unit})"
                            : $"Edited shopping item: {oldLabel} → {updated.Name}");
                })) return;
        }
        RefreshShoppingViews();
    }

    private void EditShoppingItem(ShoppingItem item) => AddShoppingItem(item);

    private void DeleteShoppingItem(ShoppingItem item)
    {
        if (MessageBox.Show(this, $"Remove “{item.Name}” from the shopping list?", "Delete shopping item",
                MessageBoxButtons.YesNo, MessageBoxIcon.Warning) != DialogResult.Yes) return;
        if (!CommitWithUndo("remove shopping item", () =>
            {
                data.ShoppingList.RemoveAll(s => s.Id == item.Id);
                HistoryOperations.RecordChange(data, HistoryOperations.TypeDeleted, "Shopping",
                    $"Removed from shopping list: {item.Name} ({item.Quantity} {item.Unit})");
            })) return;
        RefreshShoppingViews();
    }

    private void ClearShoppingList()
    {
        if (data.ShoppingList.Count == 0) return;
        if (MessageBox.Show(this, "Clear all items from the shopping list?\n\nYou can undo this with the Undo button or Ctrl+Z.", "Clear shopping list",
                MessageBoxButtons.YesNo, MessageBoxIcon.Warning) != DialogResult.Yes) return;
        var count = data.ShoppingList.Count;
        if (!CommitWithUndo("clear shopping list", () =>
            {
                data.ShoppingList.Clear();
                HistoryOperations.RecordChange(data, HistoryOperations.TypeDeleted, "Shopping",
                    $"Cleared shopping list ({count} item{(count == 1 ? "" : "s")})");
            })) return;
        RefreshShoppingViews();
    }

    private void UpdateShoppingQuantity(ShoppingItem item, int quantity)
    {
        var stored = data.ShoppingList.FirstOrDefault(s => s.Id == item.Id);
        if (stored is null) return;
        if (!CommitWithUndo("change shopping quantity", () => stored.Quantity = quantity)) return;
        SyncQuantityDropdowns($"shopping:{item.Id}", quantity);
        RefreshShoppingViews();
    }

    private void UseFilament(Spool spool)
    {
        var stored = data.Spools.FirstOrDefault(s => s.Id == spool.Id);
        if (stored is null) return;
        SpoolInventory.Normalize(stored);
        if (stored.SpoolRemainings.Count == 0)
        {
            MessageBox.Show(this, "There is no spool left to use for this filament.", "Use filament",
                MessageBoxButtons.OK, MessageBoxIcon.Information);
            return;
        }
        var active = stored.SpoolRemainings[0];
        using var form = new EntryForm($"Use filament (open spool: {active:N0} g)");
        ComboBox? spoolChoice = null;
        if (stored.SpoolRemainings.Count > 1)
        {
            var choices = stored.SpoolRemainings
                .Select((grams, index) => $"Spool {index + 1} — {grams:N0} g" + (index == 0 ? " (open)" : ""))
                .ToList();
            spoolChoice = form.AddCombo("Spool to use", choices, choices[0]);
            spoolChoice.DropDownStyle = ComboBoxStyle.DropDownList;
            spoolChoice.SelectedIndex = 0;
        }
        form.AddNumber("Grams used", Math.Min(100, active), 0, 1000000);
        if (form.ShowDialog(this) != DialogResult.OK) return;
        var used = form.Number("Grams used");
        if (used <= 0) return;
        var spoolIndex = spoolChoice?.SelectedIndex ?? 0;
        if (spoolIndex < 0 || spoolIndex >= stored.SpoolRemainings.Count)
            spoolIndex = 0;
        if (stored.SpoolRemainings[spoolIndex] <= 0)
        {
            MessageBox.Show(this, "That spool is already empty. Choose another spool or finish it.", "Use filament",
                MessageBoxButtons.OK, MessageBoxIcon.Information);
            return;
        }
        FilamentUseResult? useResult = null;
        if (!CommitWithUndo("use filament", () => useResult = InventoryOperations.RecordFilamentUse(data, stored.Id, spoolIndex, used))) return;
        RefreshViews();
        if (useResult is not null)
            UpdateStatus($"●  USED {useResult.GramsUsed:N0} g OF FILAMENT");
    }

    private void FinishSpool(Spool spool)
    {
        var stored = data.Spools.FirstOrDefault(s => s.Id == spool.Id);
        if (stored is null) return;
        SpoolInventory.Normalize(stored);
        if (stored.SpoolRemainings.Count == 0)
        {
            MessageBox.Show(this, "There is no spool to finish for this filament.", "Finish spool",
                MessageBoxButtons.OK, MessageBoxIcon.Information);
            return;
        }
        var spoolIndex = 0;
        if (stored.SpoolRemainings.Count > 1)
        {
            var choices = stored.SpoolRemainings
                .Select((grams, index) => $"Spool {index + 1} — {grams:N0} g" + (index == 0 ? " (open)" : ""))
                .ToList();
            using var choiceForm = new EntryForm("Finish spool", "Finish");
            var choice = choiceForm.AddCombo("Spool to finish", choices, choices[0]);
            choice.DropDownStyle = ComboBoxStyle.DropDownList;
            choice.SelectedIndex = 0;
            if (choiceForm.ShowDialog(this) != DialogResult.OK) return;
            spoolIndex = choice.SelectedIndex;
            if (spoolIndex < 0 || spoolIndex >= stored.SpoolRemainings.Count) return;
        }
        var remaining = stored.SpoolRemainings[spoolIndex];
        var remainingCount = stored.SpoolRemainings.Count - 1;
        var detail = remainingCount == 0
            ? "This removes the last spool from inventory."
            : $"{remainingCount} other spool(s) will remain in inventory.";
        if (MessageBox.Show(this, $"Finish spool {spoolIndex + 1} ({remaining:N0} g remaining)?\n\n{detail}\n\nYou can undo this with the Undo button or Ctrl+Z.",
                "Finish spool", MessageBoxButtons.YesNo, MessageBoxIcon.Warning) != DialogResult.Yes) return;

        SpoolFinishResult? finishResult = null;
        if (!CommitWithUndo("finish spool", () => finishResult = InventoryOperations.FinishSpoolAt(data, stored.Id, spoolIndex))) return;
        RefreshViews();
        if (finishResult is not null)
            UpdateStatus($"●  FINISHED SPOOL ({finishResult.RemainingGrams:N0} g REMAINING)");
    }

    private void UseResin(ResinBottle bottle)
    {
        var stored = data.ResinBottles.FirstOrDefault(b => b.Id == bottle.Id);
        if (stored is null) return;
        ResinBottleInventory.Normalize(stored);
        if (stored.BottleRemainings.Count == 0)
        {
            MessageBox.Show(this, "There is no bottle left to use for this resin.", "Use resin",
                MessageBoxButtons.OK, MessageBoxIcon.Information);
            return;
        }
        var active = stored.BottleRemainings[0];
        using var form = new EntryForm($"Use resin (open bottle: {active:N0} g)");
        ComboBox? bottleChoice = null;
        if (stored.BottleRemainings.Count > 1)
        {
            var choices = stored.BottleRemainings
                .Select((grams, index) => $"Bottle {index + 1} — {grams:N0} g" + (index == 0 ? " (open)" : ""))
                .ToList();
            bottleChoice = form.AddCombo("Bottle to use", choices, choices[0]);
            bottleChoice.DropDownStyle = ComboBoxStyle.DropDownList;
            bottleChoice.SelectedIndex = 0;
        }
        form.AddNumber("Grams used", Math.Min(100, active), 0, 1000000);
        if (form.ShowDialog(this) != DialogResult.OK) return;
        var used = form.Number("Grams used");
        if (used <= 0) return;
        var bottleIndex = bottleChoice?.SelectedIndex ?? 0;
        if (bottleIndex < 0 || bottleIndex >= stored.BottleRemainings.Count)
            bottleIndex = 0;
        if (stored.BottleRemainings[bottleIndex] <= 0)
        {
            MessageBox.Show(this, "That bottle is already empty. Choose another bottle or finish it.", "Use resin",
                MessageBoxButtons.OK, MessageBoxIcon.Information);
            return;
        }
        ResinUseResult? useResult = null;
        if (!CommitWithUndo("use resin", () => useResult = InventoryOperations.RecordResinUse(data, stored.Id, bottleIndex, used))) return;
        RefreshViews();
        if (useResult is not null)
            UpdateStatus($"●  USED {useResult.GramsUsed:N0} g OF RESIN");
    }

    private void FinishResinBottle(ResinBottle bottle)
    {
        var stored = data.ResinBottles.FirstOrDefault(b => b.Id == bottle.Id);
        if (stored is null) return;
        ResinBottleInventory.Normalize(stored);
        if (stored.BottleRemainings.Count == 0)
        {
            MessageBox.Show(this, "There is no bottle to finish for this resin.", "Finish bottle",
                MessageBoxButtons.OK, MessageBoxIcon.Information);
            return;
        }
        var bottleIndex = 0;
        if (stored.BottleRemainings.Count > 1)
        {
            var choices = stored.BottleRemainings
                .Select((grams, index) => $"Bottle {index + 1} — {grams:N0} g" + (index == 0 ? " (open)" : ""))
                .ToList();
            using var choiceForm = new EntryForm("Finish bottle", "Finish");
            var choice = choiceForm.AddCombo("Bottle to finish", choices, choices[0]);
            choice.DropDownStyle = ComboBoxStyle.DropDownList;
            choice.SelectedIndex = 0;
            if (choiceForm.ShowDialog(this) != DialogResult.OK) return;
            bottleIndex = choice.SelectedIndex;
            if (bottleIndex < 0 || bottleIndex >= stored.BottleRemainings.Count) return;
        }
        var remaining = stored.BottleRemainings[bottleIndex];
        var remainingCount = stored.BottleRemainings.Count - 1;
        var detail = remainingCount == 0
            ? "This removes the last bottle from inventory."
            : $"{remainingCount} other bottle(s) will remain in inventory.";
        if (MessageBox.Show(this, $"Finish bottle {bottleIndex + 1} ({remaining:N0} g remaining)?\n\n{detail}\n\nYou can undo this with the Undo button or Ctrl+Z.",
                "Finish bottle", MessageBoxButtons.YesNo, MessageBoxIcon.Warning) != DialogResult.Yes) return;

        ResinFinishResult? finishResult = null;
        if (!CommitWithUndo("finish resin bottle", () => finishResult = InventoryOperations.FinishResinBottleAt(data, stored.Id, bottleIndex))) return;
        RefreshViews();
        if (finishResult is not null)
            UpdateStatus($"●  FINISHED BOTTLE ({finishResult.RemainingGrams:N0} g REMAINING)");
    }

    private void MarkShoppingPurchased(ShoppingItem item)
    {
        var stored = data.ShoppingList.FirstOrDefault(s => s.Id == item.Id);
        if (stored is null) return;
        var mergeWithExisting = false;
        var duplicateSpool = InventoryOperations.FindDuplicateSpoolForPurchase(data, stored);
        var duplicateResin = duplicateSpool is null ? InventoryOperations.FindDuplicateResinForPurchase(data, stored) : null;
        var duplicateNozzle = duplicateSpool is null && duplicateResin is null ? InventoryOperations.FindDuplicateNozzleForPurchase(data, stored) : null;
        if (duplicateSpool is not null)
        {
            var choice = MessageBox.Show(this,
                $"A matching filament already exists:\n\n{duplicateSpool.Brand} {duplicateSpool.Type} · {duplicateSpool.Color} · {duplicateSpool.Diameter} · {duplicateSpool.SpoolWeightGrams:N0} g\nQuantity in stock: {duplicateSpool.Quantity}\n\n" +
                "Yes = Merge into existing (add spools)\nNo = Add as a separate entry\nCancel = Go back",
                "Possible duplicate", MessageBoxButtons.YesNoCancel, MessageBoxIcon.Question, MessageBoxDefaultButton.Button1);
            if (choice == DialogResult.Cancel) return;
            mergeWithExisting = choice == DialogResult.Yes;
        }
        else if (duplicateResin is not null)
        {
            var choice = MessageBox.Show(this,
                $"A matching resin already exists:\n\n{duplicateResin.Brand} {duplicateResin.Type} · {duplicateResin.Color} · {duplicateResin.BottleWeightGrams:N0} g\nQuantity in stock: {duplicateResin.Quantity}\n\n" +
                "Yes = Merge into existing (add bottles)\nNo = Add as a separate entry\nCancel = Go back",
                "Possible duplicate", MessageBoxButtons.YesNoCancel, MessageBoxIcon.Question, MessageBoxDefaultButton.Button1);
            if (choice == DialogResult.Cancel) return;
            mergeWithExisting = choice == DialogResult.Yes;
        }
        else if (duplicateNozzle is not null)
        {
            var choice = MessageBox.Show(this,
                $"A matching nozzle already exists:\n\n{duplicateNozzle.PrinterBrand} {duplicateNozzle.System} · {duplicateNozzle.Diameter} · {duplicateNozzle.Material}\nQuantity in stock: {duplicateNozzle.Quantity}\n\n" +
                "Yes = Merge into existing (add quantity)\nNo = Add as a separate entry\nCancel = Go back",
                "Possible duplicate", MessageBoxButtons.YesNoCancel, MessageBoxIcon.Question, MessageBoxDefaultButton.Button1);
            if (choice == DialogResult.Cancel) return;
            mergeWithExisting = choice == DialogResult.Yes;
        }
        if (MessageBox.Show(this, $"Move “{stored.Name}” ({stored.Quantity} {stored.Unit}) into inventory?", "Mark as purchased",
                MessageBoxButtons.YesNo, MessageBoxIcon.Question) != DialogResult.Yes) return;

        if (!CommitWithUndo(mergeWithExisting ? "mark item purchased (merged)" : "mark item purchased",
                () => InventoryOperations.ConvertShoppingItemToInventory(data, stored.Id, null, mergeWithExisting))) return;
        RefreshViews();
    }

    private void AddLowStockToShoppingList()
    {
        PushUndo("add low-stock items");
        var result = InventoryOperations.AddLowStockToShoppingList(data, settings);
        if (result.Added.Count == 0)
        {
            undoStack.RemoveAt(undoStack.Count - 1);
            UpdateUndoButton();
            MessageBox.Show(this,
                result.AlreadyOnList > 0
                    ? "All low-stock items are already on the shopping list."
                    : "There are no low-stock items right now.",
                "Low-stock items", MessageBoxButtons.OK, MessageBoxIcon.Information);
            return;
        }
        if (!SaveDataOnly())
        {
            data = EmbeddedStore.Clone(undoStack[undoStack.Count - 1].Data);
            undoStack.RemoveAt(undoStack.Count - 1);
            UpdateUndoButton();
            RefreshViews();
            return;
        }
        UpdateUndoButton();
        RefreshShoppingViews();
        var summary = $"Added {result.Added.Count} low-stock item{(result.Added.Count == 1 ? "" : "s")} to the shopping list.";
        if (result.AlreadyOnList > 0)
            summary += $" {result.AlreadyOnList} item{(result.AlreadyOnList == 1 ? " was" : "s were")} already on the list.";
        MessageBox.Show(this, summary, "Low-stock items", MessageBoxButtons.OK, MessageBoxIcon.Information);
    }
}
