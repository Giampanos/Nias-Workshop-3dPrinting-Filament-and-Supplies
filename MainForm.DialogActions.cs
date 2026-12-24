using System;
using System.IO;
using System.Linq;
using System.Text;
using System.Windows.Forms;

namespace NiasWorkshop;

public sealed partial class MainForm
{
    private void OpenSettings()
    {
        using var form = new EntryForm("Low-stock settings");
        form.AddNumber("Filament low at quantity ≤", settings.FilamentQuantityThreshold, 0, 100000);
        form.AddNumber("Filament low at remaining ≤ %", settings.FilamentRemainingPercent, 1, 100);
        form.AddNumber("Resin low at quantity ≤", settings.ResinQuantityThreshold, 0, 100000);
        form.AddNumber("Resin low at remaining ≤ %", settings.ResinRemainingPercent, 1, 100);
        form.AddNumber("Nozzle low at quantity ≤", settings.NozzleQuantityThreshold, 0, 100000);
        if (form.ShowDialog(this) != DialogResult.OK) return;
        var updated = new LowStockSettings
        {
            FilamentQuantityThreshold = form.Number("Filament low at quantity ≤"),
            FilamentRemainingPercent = form.Number("Filament low at remaining ≤ %"),
            ResinQuantityThreshold = form.Number("Resin low at quantity ≤"),
            ResinRemainingPercent = form.Number("Resin low at remaining ≤ %"),
            NozzleQuantityThreshold = form.Number("Nozzle low at quantity ≤")
        };
        updated.Normalize();
        SettingsStore.SaveLowStock(updated);
        settings = updated;
        RefreshViews();
        UpdateStatus("●  LOW-STOCK SETTINGS SAVED");
    }

    private void ExportBackupFile()
    {
        using var dialog = new SaveFileDialog
        {
            Title = "Export inventory backup",
            Filter = "Nias Workshop backup (*.json)|*.json|All files (*.*)|*.*",
            DefaultExt = "json",
            AddExtension = true,
            OverwritePrompt = true,
            FileName = $"NiasWorkshop-backup-{DateTime.Now:yyyy-MM-dd-HHmm}.json",
            InitialDirectory = Environment.GetFolderPath(Environment.SpecialFolder.DesktopDirectory)
        };
        if (dialog.ShowDialog(this) != DialogResult.OK) return;
        try
        {
            EmbeddedStore.ExportBackupFile(data, dialog.FileName);
            var exportedAt = DateTime.UtcNow;
            InventoryMemory.SaveBackupExport(exportedAt, currentGeneration);
            lastBackupExportUtc = exportedAt;
            lastBackupExportGeneration = currentGeneration;
            dirtyPages.Add(overviewPage);
            RefreshViews();
            UpdateStatus("●  BACKUP EXPORTED TO " + dialog.FileName);
            MessageBox.Show(this, "Backup exported to:\n\n" + dialog.FileName +
                "\n\nKeep this file safe. You can restore it later with Import Backup on the Backups & File Sync tab.",
                "Export Backup", MessageBoxButtons.OK, MessageBoxIcon.Information);
        }
        catch (Exception ex)
        {
            MessageBox.Show(this, "Could not export the backup file.\n\n" + ex.Message,
                "Export failed", MessageBoxButtons.OK, MessageBoxIcon.Error);
        }
    }

    private void ImportBackupFile()
    {
        using var dialog = new OpenFileDialog
        {
            Title = "Import inventory backup",
            Filter = "Nias Workshop backup (*.json)|*.json|All files (*.*)|*.*",
            CheckFileExists = true,
            Multiselect = false,
            InitialDirectory = Environment.GetFolderPath(Environment.SpecialFolder.DesktopDirectory)
        };
        if (dialog.ShowDialog(this) != DialogResult.OK) return;
        InventoryData imported;
        try
        {
            imported = EmbeddedStore.ImportBackupFile(dialog.FileName);
        }
        catch (Exception ex)
        {
            MessageBox.Show(this, "Could not import the backup file.\n\n" + ex.Message,
                "Import failed", MessageBoxButtons.OK, MessageBoxIcon.Error);
            return;
        }
        if (MessageBox.Show(this,
                $"Import “{Path.GetFileName(dialog.FileName)}”?\n\n{imported.Spools.Count} filament entries, {imported.ResinBottles.Count} resin entries, {imported.Nozzles.Count} nozzle entries, {imported.ShoppingList.Count} shopping items.\n\nYour current inventory will be replaced. It is automatically backed up first, and you can also use Undo.",
                "Import backup", MessageBoxButtons.YesNo, MessageBoxIcon.Warning) != DialogResult.Yes) return;

        PushUndo("import backup file");
        var previous = data;
        data = imported;
        HistoryOperations.RecordRestore(data, $"Imported backup file: {Path.GetFileName(dialog.FileName)}");
        if (!SaveDataOnly())
        {
            data = previous;
            undoStack.RemoveAt(undoStack.Count - 1);
            UpdateUndoButton();
            return;
        }
        RefreshViews();
        UpdateUndoButton();
        UpdateStatus("●  BACKUP IMPORTED FROM FILE");
    }

    private void OpenBackups()
    {
        var backups = EmbeddedStore.ListBackups();
        if (backups.Count == 0)
        {
            MessageBox.Show(this, "No backups are available yet.\n\nA backup is created automatically before each save.", "Backups",
                MessageBoxButtons.OK, MessageBoxIcon.Information);
            return;
        }
        using var form = new BackupForm(backups);
        if (form.ShowDialog(this) != DialogResult.OK || form.SelectedBackup is null) return;
        var chosen = BackupOperations.SelectBySlot(backups, form.SelectedBackup.Slot) ?? form.SelectedBackup;
        var when = chosen.SavedAtUtc.HasValue ? chosen.SavedAtUtc.Value.ToLocalTime().ToString("yyyy-MM-dd HH:mm:ss") : "an unknown time";
        if (MessageBox.Show(this,
                $"Restore the backup from {when}?\n\nYour current inventory will be replaced. It is automatically backed up first, and you can also use Undo.",
                "Restore backup", MessageBoxButtons.YesNo, MessageBoxIcon.Warning) != DialogResult.Yes) return;
        PushUndo("restore backup");
        var previous = data;
        data = BackupOperations.PrepareRestore(chosen);
        HistoryOperations.RecordRestore(data, $"Restored built-in backup from {when}");
        if (!SaveDataOnly())
        {
            data = previous;
            undoStack.RemoveAt(undoStack.Count - 1);
            UpdateUndoButton();
            return;
        }
        RefreshViews();
        UpdateUndoButton();
        UpdateStatus("●  BACKUP RESTORED");
    }

    private bool HasInventoryToExport() =>
        data.Spools.Count > 0 || data.ResinBottles.Count > 0 || data.Nozzles.Count > 0;

    private void ExportOverviewList()
    {
        if (!HasInventoryToExport())
        {
            MessageBox.Show(this, "There is nothing in the inventory to export.", "Export list", MessageBoxButtons.OK, MessageBoxIcon.Information);
            return;
        }
        const string programName = "Nias Workshop 3D Printing Filament & Supplies";
        var exportedAt = DateTime.Now;
        using var dialog = new SaveFileDialog
        {
            Title = "Export list",
            Filter = "Text files (*.txt)|*.txt|All files (*.*)|*.*",
            DefaultExt = "txt",
            AddExtension = true,
            OverwritePrompt = true,
            FileName = $"{programName} list {exportedAt:yyyy-MM-dd}.txt",
            InitialDirectory = Environment.GetFolderPath(Environment.SpecialFolder.DesktopDirectory)
        };
        if (dialog.ShowDialog(this) != DialogResult.OK) return;

        try
        {
            File.WriteAllText(dialog.FileName, ExportService.BuildInventoryText(data, exportedAt), new UTF8Encoding(true));
        }
        catch (Exception ex)
        {
            MessageBox.Show(this, "Could not export the list.\n\n" + ex.Message, "Export list", MessageBoxButtons.OK, MessageBoxIcon.Error);
            return;
        }

        status.Text = "●  LIST EXPORTED TO " + dialog.FileName;
        MessageBox.Show(this, "List exported to:\n\n" + dialog.FileName, "Export list", MessageBoxButtons.OK, MessageBoxIcon.Information);
    }

    private void ExportOverviewCsv()
    {
        if (!HasInventoryToExport())
        {
            MessageBox.Show(this, "There is nothing in the inventory to export.", "Export CSV", MessageBoxButtons.OK, MessageBoxIcon.Information);
            return;
        }
        var exportedAt = DateTime.Now;
        using var dialog = new SaveFileDialog
        {
            Title = "Export inventory CSV",
            Filter = "CSV files (*.csv)|*.csv|All files (*.*)|*.*",
            DefaultExt = "csv",
            AddExtension = true,
            OverwritePrompt = true,
            FileName = $"NiasWorkshop-inventory-{exportedAt:yyyy-MM-dd}.csv",
            InitialDirectory = Environment.GetFolderPath(Environment.SpecialFolder.DesktopDirectory)
        };
        if (dialog.ShowDialog(this) != DialogResult.OK) return;

        try
        {
            File.WriteAllText(dialog.FileName, ExportService.BuildInventoryCsv(data), new UTF8Encoding(true));
        }
        catch (Exception ex)
        {
            MessageBox.Show(this, "Could not export the CSV file.\n\n" + ex.Message, "Export CSV", MessageBoxButtons.OK, MessageBoxIcon.Error);
            return;
        }

        status.Text = "●  CSV EXPORTED TO " + dialog.FileName;
        MessageBox.Show(this, "CSV exported to:\n\n" + dialog.FileName, "Export CSV", MessageBoxButtons.OK, MessageBoxIcon.Information);
    }

    private void CopyShoppingList()
    {
        if (data.ShoppingList.Count == 0)
        {
            MessageBox.Show(this, "The shopping list is empty.", "Copy shopping list",
                MessageBoxButtons.OK, MessageBoxIcon.Information);
            return;
        }
        try
        {
            Clipboard.SetText(ExportService.BuildShoppingListText(data, DateTime.Now));
        }
        catch (Exception ex)
        {
            MessageBox.Show(this, "Could not copy the shopping list to the clipboard.\n\n" + ex.Message,
                "Copy shopping list", MessageBoxButtons.OK, MessageBoxIcon.Error);
            return;
        }
        UpdateStatus("●  SHOPPING LIST COPIED TO CLIPBOARD");
        MessageBox.Show(this, "Shopping list copied to the clipboard.", "Copy shopping list",
            MessageBoxButtons.OK, MessageBoxIcon.Information);
    }

    private void ExportShoppingCsv()
    {
        if (data.ShoppingList.Count == 0)
        {
            MessageBox.Show(this, "The shopping list is empty.", "Export shopping CSV",
                MessageBoxButtons.OK, MessageBoxIcon.Information);
            return;
        }
        using var dialog = new SaveFileDialog
        {
            Title = "Export shopping list CSV",
            Filter = "CSV files (*.csv)|*.csv|All files (*.*)|*.*",
            DefaultExt = "csv",
            AddExtension = true,
            OverwritePrompt = true,
            FileName = $"NiasWorkshop-shopping-{DateTime.Now:yyyy-MM-dd}.csv",
            InitialDirectory = Environment.GetFolderPath(Environment.SpecialFolder.DesktopDirectory)
        };
        if (dialog.ShowDialog(this) != DialogResult.OK) return;
        try
        {
            File.WriteAllText(dialog.FileName, ExportService.BuildShoppingCsv(data), new UTF8Encoding(true));
        }
        catch (Exception ex) when (ex is IOException || ex is UnauthorizedAccessException || ex is ArgumentException)
        {
            MessageBox.Show(this, "Could not export the shopping CSV file.\n\n" + ex.Message, "Export shopping CSV",
                MessageBoxButtons.OK, MessageBoxIcon.Error);
            return;
        }
        UpdateStatus("●  SHOPPING CSV EXPORTED TO " + dialog.FileName);
        MessageBox.Show(this, "Shopping CSV exported to:\n\n" + dialog.FileName, "Export shopping CSV",
            MessageBoxButtons.OK, MessageBoxIcon.Information);
    }

    private void PrintShoppingList()
    {
        if (data.ShoppingList.Count == 0)
        {
            MessageBox.Show(this, "The shopping list is empty.", "Print shopping list",
                MessageBoxButtons.OK, MessageBoxIcon.Information);
            return;
        }
        var body = ExportService.BuildShoppingListText(data, DateTime.Now);
        PrintService.PrintText(this, "Nias Workshop shopping list", "Nias Workshop — Shopping list", body);
    }

    private void ExportHistoryCsv()
    {
        if (data.History.Count == 0)
        {
            MessageBox.Show(this, "There is no history to export yet.", "Export history CSV",
                MessageBoxButtons.OK, MessageBoxIcon.Information);
            return;
        }
        using var dialog = new SaveFileDialog
        {
            Title = "Export history CSV",
            Filter = "CSV files (*.csv)|*.csv|All files (*.*)|*.*",
            DefaultExt = "csv",
            AddExtension = true,
            OverwritePrompt = true,
            FileName = $"NiasWorkshop-history-{DateTime.Now:yyyy-MM-dd}.csv",
            InitialDirectory = Environment.GetFolderPath(Environment.SpecialFolder.DesktopDirectory)
        };
        if (dialog.ShowDialog(this) != DialogResult.OK) return;
        try
        {
            File.WriteAllText(dialog.FileName, ExportService.BuildHistoryCsv(data), new UTF8Encoding(true));
        }
        catch (Exception ex) when (ex is IOException || ex is UnauthorizedAccessException || ex is ArgumentException)
        {
            MessageBox.Show(this, "Could not export the history CSV file.\n\n" + ex.Message, "Export history CSV",
                MessageBoxButtons.OK, MessageBoxIcon.Error);
            return;
        }
        UpdateStatus("●  HISTORY CSV EXPORTED TO " + dialog.FileName);
        MessageBox.Show(this, "History CSV exported to:\n\n" + dialog.FileName, "Export history CSV",
            MessageBoxButtons.OK, MessageBoxIcon.Information);
    }

    private void PrintInventoryList()
    {
        if (!HasInventoryToExport())
        {
            MessageBox.Show(this, "There is nothing in the inventory to print.", "Print inventory",
                MessageBoxButtons.OK, MessageBoxIcon.Information);
            return;
        }
        PrintService.PrintText(this, "Nias Workshop inventory", "Nias Workshop — Inventory",
            ExportService.BuildInventoryText(data, DateTime.Now));
    }

    private void PrintSpoolLabels()
    {
        if (!data.Spools.Any(spool => spool.Quantity > 0) && !data.ResinBottles.Any(bottle => bottle.Quantity > 0))
        {
            MessageBox.Show(this, "There are no spools or resin bottles in stock to label.", "Print spool labels",
                MessageBoxButtons.OK, MessageBoxIcon.Information);
            return;
        }
        PrintService.PrintText(this, "Nias Workshop spool labels", "Nias Workshop — Spool labels",
            LabelService.BuildInventoryLabels(data, DateTime.Now));
    }

    private void PrintHistory()
    {
        if (data.History.Count == 0)
        {
            MessageBox.Show(this, "There is no history to print yet.", "Print history",
                MessageBoxButtons.OK, MessageBoxIcon.Information);
            return;
        }
        PrintService.PrintText(this, "Nias Workshop history", "Nias Workshop — Usage history",
            ExportService.BuildHistoryText(data, DateTime.Now));
    }
}
