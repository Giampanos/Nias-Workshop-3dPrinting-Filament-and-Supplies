using System;
using System.Collections.Generic;
using System.Drawing;
using System.Globalization;
using System.Linq;
using System.Windows.Forms;

namespace NiasWorkshop;

public sealed partial class MainForm
{
    // Pixel metrics used by the responsive card rows. Stored on each card's
    // Tag so ResizeListRows can reflow labels and progress tracks on resize.
    private sealed class RowMetrics
    {
        public int Shift { get; }
        public int Right { get; }

        public RowMetrics(int shift, int right)
        {
            Shift = shift;
            Right = right;
        }
    }

    private int P(int value) => S(value);
    private int RowMinWidth => S(560);

    private void RefreshViews()
    {
        dirtyPages.Add(filamentPage);
        dirtyPages.Add(resinPage);
        dirtyPages.Add(nozzlePage);
        dirtyPages.Add(overviewPage);
        dirtyPages.Add(shoppingPage);
        dirtyPages.Add(historyPage);
        dirtyPages.Add(backupSyncPage);
        RefreshVisiblePage();
    }

    private void RefreshVisiblePage()
    {
        var focusName = ActiveControl?.Name;
        var page = mainTabs.SelectedTab;
        if (page is not null && dirtyPages.Remove(page))
        {
            if (page == filamentPage) PopulateFilamentCards(filamentCards);
            else if (page == resinPage) PopulateResinCards(resinCards);
            else if (page == nozzlePage) PopulateNozzleCards(nozzleCards);
            else if (page == overviewPage) PopulateOverviewList();
            else if (page == shoppingPage) PopulateShoppingCards();
            else if (page == historyPage) PopulateHistoryCards();
            else if (page == backupSyncPage) PopulateBackupSyncCards();
        }
        UpdateStatus();
        RestoreControlFocus(focusName);
    }

    private void RestoreControlFocus(string? name)
    {
        if (name is null || name.Length == 0 || name.IndexOf('|') < 0) return;
        var target = FindControlByName(this, name);
        if (target is not null && target.CanFocus) target.Focus();
    }

    private static Control? FindControlByName(Control parent, string name)
    {
        if (parent.Name == name) return parent;
        foreach (Control child in parent.Controls)
        {
            var found = FindControlByName(child, name);
            if (found is not null) return found;
        }
        return null;
    }

    private void PopulateFilamentCards(Panel cards)
    {
        var items = ViewLogic.FilterSpools(data.Spools, searchBox.Text, viewCombo.SelectedIndex, sortCombo.SelectedIndex);
        var rows = new List<Control> { SectionHeading("FILAMENT") };
        if (items.Count == 0) rows.Add(OverviewEmptyRow(ViewLogic.EmptyMessage("filament", searchBox.Text, viewCombo.SelectedIndex)));
        foreach (var spool in items)
            rows.Add(MakeOverviewRow("FILAMENT",
                $"{spool.Brand}  ·  {spool.Type}  ·  {spool.Color}",
                SpoolDetails(spool),
                spool.Quantity, quantity => UpdateSpoolQuantity(spool, quantity),
                () => EditSpool(spool), () => DeleteSpool(spool), $"spool:{spool.Id}",
                "Use…", () => UseFilament(spool), "Finish spool", () => FinishSpool(spool), SpoolProgress(spool)));
        ReplaceListRows(cards, rows);
    }

    private void PopulateResinCards(Panel cards)
    {
        var items = ViewLogic.FilterResinBottles(data.ResinBottles, searchBox.Text, viewCombo.SelectedIndex, sortCombo.SelectedIndex);
        var rows = new List<Control> { SectionHeading("RESIN") };
        if (items.Count == 0) rows.Add(OverviewEmptyRow(ViewLogic.EmptyMessage("resin", searchBox.Text, viewCombo.SelectedIndex)));
        foreach (var bottle in items)
            rows.Add(MakeOverviewRow("RESIN",
                $"{bottle.Brand}  ·  {bottle.Type}  ·  {bottle.Color}",
                ResinDetails(bottle),
                bottle.Quantity, quantity => UpdateResinQuantity(bottle, quantity),
                () => EditResin(bottle), () => DeleteResin(bottle), $"resin:{bottle.Id}",
                "Use…", () => UseResin(bottle), "Finish bottle", () => FinishResinBottle(bottle), ResinProgress(bottle),
                settings.ResinRemainingPercent));
        ReplaceListRows(cards, rows);
    }

    private void PopulateNozzleCards(Panel cards)
    {
        var items = ViewLogic.FilterNozzles(data.Nozzles, searchBox.Text, viewCombo.SelectedIndex, sortCombo.SelectedIndex);
        var rows = new List<Control> { SectionHeading("NOZZLES") };
        if (items.Count == 0) rows.Add(OverviewEmptyRow(ViewLogic.EmptyMessage("nozzle", searchBox.Text, viewCombo.SelectedIndex)));
        foreach (var nozzle in items)
            rows.Add(MakeOverviewRow("NOZZLE",
                $"{nozzle.PrinterBrand}  ·  {nozzle.System}",
                NozzleDetails(nozzle),
                nozzle.Quantity, quantity => UpdateNozzleQuantity(nozzle, quantity),
                () => EditNozzle(nozzle), () => DeleteNozzle(nozzle), $"nozzle:{nozzle.Id}"));
        ReplaceListRows(cards, rows);
    }

    private void PopulateOverviewList()
    {
        var rows = new List<Control>();
        if (storageIssue is not null)
            rows.Add(MakeNoticeRow("STORAGE WARNING", storageIssue, Theme.Danger, showBackupButton: false));
        if (BackupDue())
            rows.Add(MakeNoticeRow("BACKUP REMINDER", BackupDueText() + "  Export a backup to keep your inventory safe.", Theme.ProgressMid, showBackupButton: true));
        rows.Add(SectionHeading("FILAMENT"));
        var spools = ViewLogic.FilterSpools(data.Spools, searchBox.Text, viewCombo.SelectedIndex, sortCombo.SelectedIndex);
        if (spools.Count == 0) rows.Add(OverviewEmptyRow(ViewLogic.EmptyMessage("filament", searchBox.Text, viewCombo.SelectedIndex)));
        foreach (var spool in spools)
            rows.Add(MakeOverviewRow("FILAMENT",
                $"{spool.Brand}  ·  {spool.Type}  ·  {spool.Color}",
                SpoolDetails(spool),
                spool.Quantity, quantity => UpdateSpoolQuantity(spool, quantity),
                () => EditSpool(spool), () => DeleteSpool(spool), $"spool:{spool.Id}",
                "Use…", () => UseFilament(spool), "Finish spool", () => FinishSpool(spool), SpoolProgress(spool)));

        rows.Add(SectionHeading("RESIN"));
        var bottles = ViewLogic.FilterResinBottles(data.ResinBottles, searchBox.Text, viewCombo.SelectedIndex, sortCombo.SelectedIndex);
        if (bottles.Count == 0) rows.Add(OverviewEmptyRow(ViewLogic.EmptyMessage("resin", searchBox.Text, viewCombo.SelectedIndex)));
        foreach (var bottle in bottles)
            rows.Add(MakeOverviewRow("RESIN",
                $"{bottle.Brand}  ·  {bottle.Type}  ·  {bottle.Color}",
                ResinDetails(bottle),
                bottle.Quantity, quantity => UpdateResinQuantity(bottle, quantity),
                () => EditResin(bottle), () => DeleteResin(bottle), $"resin:{bottle.Id}",
                "Use…", () => UseResin(bottle), "Finish bottle", () => FinishResinBottle(bottle), ResinProgress(bottle),
                settings.ResinRemainingPercent));

        rows.Add(SectionHeading("NOZZLES"));
        var nozzles = ViewLogic.FilterNozzles(data.Nozzles, searchBox.Text, viewCombo.SelectedIndex, sortCombo.SelectedIndex);
        if (nozzles.Count == 0) rows.Add(OverviewEmptyRow(ViewLogic.EmptyMessage("nozzle", searchBox.Text, viewCombo.SelectedIndex)));
        foreach (var nozzle in nozzles)
            rows.Add(MakeOverviewRow("NOZZLE",
                $"{nozzle.PrinterBrand}  ·  {nozzle.System}",
                NozzleDetails(nozzle),
                nozzle.Quantity, quantity => UpdateNozzleQuantity(nozzle, quantity),
                () => EditNozzle(nozzle), () => DeleteNozzle(nozzle), $"nozzle:{nozzle.Id}"));
        ReplaceListRows(overviewList, rows);
    }

    private void PopulateShoppingCards()
    {
        var shoppingItems = ViewLogic.FilterShopping(data.ShoppingList, searchBox.Text, sortCombo.SelectedIndex);
        var rows = new List<Control> { SectionHeading("SHOPPING LIST") };
        if (shoppingItems.Count == 0)
            rows.Add(OverviewEmptyRow(string.IsNullOrWhiteSpace(searchBox.Text) ? "Your shopping list is empty" : "No shopping-list items match your search"));
        foreach (var item in shoppingItems)
        {
            var price = InventoryOperations.ShoppingItemUnitPrice(item);
            var details = $"{item.Quantity} {item.Unit} needed";
            if (price > 0) details += $"  ·  {price:0.00} each  ·  est. {price * item.Quantity:0.00}";
            if (!string.IsNullOrWhiteSpace(item.Notes)) details += "  ·  " + item.Notes;
            rows.Add(MakeOverviewRow(item.Category.ToUpperInvariant(), item.Name,
                details,
                item.Quantity, quantity => UpdateShoppingQuantity(item, quantity),
                () => EditShoppingItem(item), () => DeleteShoppingItem(item), $"shopping:{item.Id}",
                "Bought", () => MarkShoppingPurchased(item)));
        }
        ReplaceListRows(shoppingCards, rows);
    }

    private void PopulateHistoryCards()
    {
        var rows = new List<Control> { SectionHeading("HISTORY INSIGHTS") };
        var usageByMonth = HistoryOperations.FilamentUsageByMonth(data);
        var currentMonth = DateTime.UtcNow.ToString("yyyy-MM", CultureInfo.InvariantCulture);
        var currentMonthSummary = usageByMonth.FirstOrDefault(month => month.Month == currentMonth);
        var currentGrams = currentMonthSummary?.Grams ?? 0;
        var currentEvents = currentMonthSummary?.Events ?? 0;
        rows.Add(MakeHistoryRow("FILAMENT",
            $"{HistoryOperations.TotalFilamentUsed(data):N0} g used in total",
            $"{currentMonth}: {currentGrams:N0} g across {currentEvents} use event{(currentEvents == 1 ? "" : "s")}"));
        var resinUsageByMonth = HistoryOperations.ResinUsageByMonth(data);
        var resinMonthSummary = resinUsageByMonth.FirstOrDefault(month => month.Month == currentMonth);
        var resinGrams = resinMonthSummary?.Grams ?? 0;
        var resinEvents = resinMonthSummary?.Events ?? 0;
        rows.Add(MakeHistoryRow("RESIN",
            $"{HistoryOperations.TotalResinUsed(data):N0} g used in total",
            $"{currentMonth}: {resinGrams:N0} g across {resinEvents} use event{(resinEvents == 1 ? "" : "s")}"));
        var purchaseCount = HistoryOperations.PurchaseCount(data);
        rows.Add(MakeHistoryRow("SPEND",
            $"{HistoryOperations.TotalPurchaseSpend(data):0.00} recorded purchase spend",
            $"{purchaseCount} purchase event{(purchaseCount == 1 ? "" : "s")} in history"));

        rows.Add(SectionHeading("FILAMENT USED PER MONTH"));
        if (usageByMonth.Count == 0) rows.Add(OverviewEmptyRow("No filament usage events recorded yet"));
        foreach (var month in usageByMonth.Take(12))
            rows.Add(MakeHistoryRow("USAGE", month.Month,
                $"{month.Grams:N0} g  ·  {month.Events} use event{(month.Events == 1 ? "" : "s")}"));

        rows.Add(SectionHeading("RESIN USED PER MONTH"));
        if (resinUsageByMonth.Count == 0) rows.Add(OverviewEmptyRow("No resin usage events recorded yet"));
        foreach (var month in resinUsageByMonth.Take(12))
            rows.Add(MakeHistoryRow("USAGE", month.Month,
                $"{month.Grams:N0} g  ·  {month.Events} use event{(month.Events == 1 ? "" : "s")}"));

        var spendByMonth = HistoryOperations.SpendByMonth(data);
        rows.Add(SectionHeading("SPEND HISTORY"));
        if (spendByMonth.Count == 0) rows.Add(OverviewEmptyRow("No purchase events recorded yet"));
        foreach (var month in spendByMonth.Take(12))
            rows.Add(MakeHistoryRow("SPEND", month.Month,
                $"{month.Amount:0.00}  ·  {month.Purchases} purchase event{(month.Purchases == 1 ? "" : "s")}"));

        rows.Add(SectionHeading("USAGE BY BRAND (LAST 90 DAYS)"));
        var brandUsage = InsightsService.UsageByBrand(data.History);
        if (brandUsage.Count == 0) rows.Add(OverviewEmptyRow("No filament usage recorded in the last 90 days"));
        foreach (var brand in brandUsage.Take(10))
            rows.Add(MakeHistoryRow("BRAND", brand.Brand,
                $"{brand.Grams:N0} g  ·  {brand.Events} use event{(brand.Events == 1 ? "" : "s")}"));

        rows.Add(SectionHeading("PROJECTED RUN-OUT"));
        var projections = data.Spools
            .Where(spool => spool.Quantity > 0 && IsLowStock(spool))
            .Select(spool => (spool, forecast: InsightsService.Forecast(spool, data.History)))
            .Where(entry => entry.forecast.RunOutUtc is not null)
            .OrderBy(entry => entry.forecast.RunOutUtc)
            .Take(10)
            .ToList();
        if (projections.Count == 0) rows.Add(OverviewEmptyRow("No low-stock spool has enough recent usage to forecast a run-out date"));
        foreach (var (spool, forecast) in projections)
            rows.Add(MakeHistoryRow("FORECAST", $"{spool.Brand}  ·  {spool.Type}  ·  {spool.Color}",
                $"{InsightsService.RunOutText(forecast)}  ·  {forecast.RemainingGrams:N0} g left"));

        rows.Add(SectionHeading("PROJECTED RESIN RUN-OUT"));
        var resinProjections = data.ResinBottles
            .Where(bottle => bottle.Quantity > 0 && IsLowStock(bottle))
            .Select(bottle => (bottle, forecast: InsightsService.Forecast(bottle, data.History)))
            .Where(entry => entry.forecast.RunOutUtc is not null)
            .OrderBy(entry => entry.forecast.RunOutUtc)
            .Take(10)
            .ToList();
        if (resinProjections.Count == 0) rows.Add(OverviewEmptyRow("No low-stock resin bottle has enough recent usage to forecast a run-out date"));
        foreach (var (bottle, forecast) in resinProjections)
            rows.Add(MakeHistoryRow("FORECAST", $"{bottle.Brand}  ·  {bottle.Type}  ·  {bottle.Color}",
                $"{InsightsService.RunOutText(forecast)}  ·  {forecast.RemainingGrams:N0} g left"));

        rows.Add(SectionHeading("RECENTLY FINISHED SPOOLS"));
        var finished = HistoryOperations.RecentFinishedSpools(data, 10);
        if (finished.Count == 0) rows.Add(OverviewEmptyRow("No finished spools recorded yet"));
        foreach (var entry in finished)
            rows.Add(MakeHistoryRow("FINISHED", entry.Summary, HistoryDetails(entry)));

        rows.Add(SectionHeading("RECENTLY FINISHED BOTTLES"));
        var finishedBottles = HistoryOperations.RecentFinishedResin(data, 10);
        if (finishedBottles.Count == 0) rows.Add(OverviewEmptyRow("No finished resin bottles recorded yet"));
        foreach (var entry in finishedBottles)
            rows.Add(MakeHistoryRow("FINISHED", entry.Summary, HistoryDetails(entry)));

        rows.Add(SectionHeading("RECENT ACTIVITY"));
        var recent = HistoryOperations.RecentEvents(data, 30);
        if (recent.Count == 0) rows.Add(OverviewEmptyRow("No history events recorded yet"));
        foreach (var entry in recent)
            rows.Add(MakeHistoryRow(HistoryEventLabel(entry.EventType), entry.Summary, HistoryDetails(entry)));
        ReplaceListRows(historyCards, rows);
    }

    private void PopulateBackupSyncCards()
    {
        var rows = new List<Control> { SectionHeading("BACKUPS") };
        var lastBackup = lastBackupExportUtc.HasValue
            ? "Last manual backup export: " + lastBackupExportUtc.Value.ToLocalTime().ToString("yyyy-MM-dd HH:mm")
            : "No manual backup export recorded yet";
        rows.Add(MakeHistoryRow("MANUAL", lastBackup,
            "Export Backup writes a portable .json file. Import Backup validates and restores a backup file you exported earlier."));
        rows.Add(MakeHistoryRow("AUTOMATIC",
            "10 rotating backups inside this EXE",
            "A backup snapshot is saved before every inventory change. Open Backups to preview, restore, or recover one."));

        rows.Add(SectionHeading("GOOGLE DRIVE SYNC (ANDROID + WINDOWS)"));
        var syncTitle = !googleDriveSync.Enabled
            ? "Not connected"
            : string.IsNullOrWhiteSpace(googleDriveSync.SyncFilePath)
                ? "Enabled, waiting for a sync file"
                : "Connected to " + googleDriveSync.SyncFilePath;
        var autoSyncText = googleDriveSync.AutoSync ? "Auto-sync on" : "Auto-sync off";
        var syncDetails = "Open Google Drive Sync to auto-detect or choose a file, pull, push, and toggle auto-sync.";
        if (googleDriveSync.Enabled && googleDriveSync.LastSyncedUtc.HasValue)
            syncDetails = "Last synced " + googleDriveSync.LastSyncedUtc.Value.ToLocalTime().ToString("yyyy-MM-dd HH:mm:ss") +
                          "  \u00B7  " + autoSyncText + "  \u00B7  " + syncDetails;
        rows.Add(MakeHistoryRow("SYNC", syncTitle, syncDetails));
        if (!string.IsNullOrWhiteSpace(googleDriveSyncMessage))
            rows.Add(MakeHistoryRow(googleDriveSyncMessageIsError ? "ERROR" : "STATUS", googleDriveSyncMessage,
                "Uses the local JSON file kept by Google Drive for Desktop; no Google sign-in, OAuth or API key is needed here."));
        ReplaceListRows(backupSyncCards, rows);
    }

    private static string HistoryEventLabel(string? eventType) => (eventType ?? "").Trim().ToUpperInvariant() switch
    {
        "SPOOLFINISHED" => "FINISHED",
        "BOTTLEFINISHED" => "FINISHED",
        var other => other.Length == 0 ? "EVENT" : other
    };

    private static string HistoryDetails(HistoryEvent entry)
    {
        var timestamp = HistoryOperations.ParseTimestampUtc(entry.TimestampUtc);
        var when = timestamp.HasValue ? timestamp.Value.ToLocalTime().ToString("yyyy-MM-dd HH:mm") : "Unknown time";
        var details = when;
        if (string.Equals(entry.EventType, HistoryOperations.TypeUsed, StringComparison.OrdinalIgnoreCase))
            details += $"  ·  {entry.Grams:N0} g";
        else if (string.Equals(entry.EventType, HistoryOperations.TypeSpoolFinished, StringComparison.OrdinalIgnoreCase))
            details += $"  ·  remaining {entry.Grams:N0} g";
        else if (string.Equals(entry.EventType, HistoryOperations.TypeBottleFinished, StringComparison.OrdinalIgnoreCase))
            details += $"  ·  remaining {entry.Grams:N0} g";
        else if (string.Equals(entry.EventType, HistoryOperations.TypePurchase, StringComparison.OrdinalIgnoreCase))
            details += $"  ·  qty {entry.Quantity}  ·  {entry.Amount:0.00}";
        if (!string.IsNullOrWhiteSpace(entry.Notes)) details += "  ·  " + entry.Notes;
        return details;
    }

    // Shared card chrome: card surface, single-pixel stroke, accent left edge.
    private void PaintCard(Panel card, Color accent)
    {
        card.Paint += (_, e) =>
        {
            using var pen = new Pen(Theme.Line);
            e.Graphics.DrawRectangle(pen, 0, 0, card.Width - 1, card.Height - 1);
            using var bar = new SolidBrush(accent);
            e.Graphics.FillRectangle(bar, 0, 0, Math.Max(1, P(3)), card.Height);
        };
    }

    private Control MakeHistoryRow(string category, string title, string details)
    {
        var card = Theme.Raised;
        var row = new Panel
        {
            Width = Math.Max(RowMinWidth, ClientSize.Width - P(90)),
            Height = P(64),
            BackColor = card,
            Margin = new Padding(0, 0, 0, P(8)),
            Tag = new RowMetrics(0, P(134)),
            AccessibleName = title,
            AccessibleDescription = details
        };
        PaintCard(row, Theme.Accent);
        var categoryLabel = new Label
        {
            Text = category,
            Location = new Point(P(18), P(8)),
            Size = new Size(P(90), P(48)),
            ForeColor = green,
            BackColor = card,
            Font = Theme.SmallSemiboldFont,
            TextAlign = ContentAlignment.MiddleLeft,
            UseMnemonic = false
        };
        var titleLabel = new Label
        {
            Text = title,
            Tag = "rowTitle",
            Location = new Point(P(116), P(8)),
            Size = new Size(Math.Max(P(140), row.Width - P(134)), P(24)),
            ForeColor = text,
            BackColor = card,
            Font = Theme.RowTitleFont,
            TextAlign = ContentAlignment.MiddleLeft,
            AutoEllipsis = true,
            UseCompatibleTextRendering = true,
            UseMnemonic = false
        };
        var detailsLabel = new Label
        {
            Text = details,
            Tag = "rowDetails",
            Location = new Point(P(116), P(31)),
            Size = new Size(Math.Max(P(140), row.Width - P(134)), P(21)),
            ForeColor = muted,
            BackColor = card,
            Font = Theme.RowDetailFont,
            TextAlign = ContentAlignment.MiddleLeft,
            AutoEllipsis = true,
            UseCompatibleTextRendering = true,
            UseMnemonic = false,
            Anchor = AnchorStyles.Top | AnchorStyles.Left | AnchorStyles.Right
        };
        row.Controls.AddRange([categoryLabel, titleLabel, detailsLabel]);
        return row;
    }

    private bool IsLowStock(Spool spool) => settings.IsLowStock(spool);
    private bool IsLowStock(ResinBottle bottle) => settings.IsLowStock(bottle);
    private bool IsLowStock(NozzleStock nozzle) => settings.IsLowStock(nozzle);

    private static double SpoolProgress(Spool spool) =>
        spool.SpoolWeightGrams <= 0 ? 0 : Math.Max(0, Math.Min(1, (double)SpoolInventory.OpenRemaining(spool) / spool.SpoolWeightGrams));

    private static double ResinProgress(ResinBottle bottle) =>
        bottle.BottleWeightGrams <= 0 ? 0 : Math.Max(0, Math.Min(1, (double)ResinBottleInventory.OpenRemaining(bottle) / bottle.BottleWeightGrams));

    private string SpoolDetails(Spool spool)
    {
        var active = SpoolInventory.OpenRemaining(spool);
        var percent = (int)Math.Round(SpoolProgress(spool) * 100);
        string details;
        if (spool.Quantity <= 0)
        {
            details = $"{spool.SpoolWeightGrams:N0} g spool  ·  {spool.Diameter}  ·  empty / used up";
        }
        else if (spool.Quantity == 1)
        {
            details = $"{spool.SpoolWeightGrams:N0} g spool  ·  {spool.Diameter}  ·  {active:N0}/{spool.SpoolWeightGrams:N0} g ({percent}%)";
        }
        else
        {
            var grouped = spool.SpoolRemainings
                .GroupBy(r => r)
                .OrderBy(g => g.Key)
                .Select(g => $"{g.Count()}×{g.Key:N0} g");
            details = $"{spool.Quantity} spools  ·  {spool.Diameter}  ·  open {active:N0} g ({percent}%)  ·  {string.Join(", ", grouped)}";
        }
        if (spool.PricePerSpool > 0) details += $"  ·  {spool.PricePerSpool:0.00} each  ·  {InsightsService.CostPerGram(spool):0.000}/g";
        if (IsLowStock(spool))
        {
            details = "LOW STOCK  ·  " + details;
            if (spool.Quantity > 0)
            {
                var forecastText = InsightsService.RunOutText(InsightsService.Forecast(spool, data.History));
                if (forecastText.Length > 0) details += "  ·  " + forecastText;
            }
        }
        return details;
    }

    private string ResinDetails(ResinBottle bottle)
    {
        var active = ResinBottleInventory.OpenRemaining(bottle);
        var percent = (int)Math.Round(ResinProgress(bottle) * 100);
        string details;
        if (bottle.Quantity <= 0)
        {
            details = $"{bottle.BottleWeightGrams:N0} g bottle  ·  empty / used up";
        }
        else if (bottle.Quantity == 1)
        {
            details = $"{bottle.BottleWeightGrams:N0} g bottle  ·  {active:N0}/{bottle.BottleWeightGrams:N0} g ({percent}%)";
        }
        else
        {
            var grouped = bottle.BottleRemainings
                .GroupBy(r => r)
                .OrderBy(g => g.Key)
                .Select(g => $"{g.Count()}×{g.Key:N0} g");
            details = $"{bottle.Quantity} bottles  ·  open {active:N0} g ({percent}%)  ·  {string.Join(", ", grouped)}";
        }
        if (bottle.PricePerBottle > 0) details += $"  ·  {bottle.PricePerBottle:0.00} each  ·  {InsightsService.CostPerGram(bottle):0.000}/g";
        if (IsLowStock(bottle))
        {
            details = "LOW STOCK  ·  " + details;
            if (bottle.Quantity > 0)
            {
                var forecastText = InsightsService.RunOutText(InsightsService.Forecast(bottle, data.History));
                if (forecastText.Length > 0) details += "  ·  " + forecastText;
            }
        }
        return details;
    }

    private string NozzleDetails(NozzleStock nozzle)
    {
        var details = $"{nozzle.Diameter}  ·  {nozzle.Material}";
        if (nozzle.PricePerUnit > 0) details += $"  ·  {nozzle.PricePerUnit:0.00} each";
        if (IsLowStock(nozzle)) details = "LOW STOCK  ·  " + details;
        return details;
    }

    private void ReplaceListRows(Panel list, List<Control> rows)
    {
        var scroll = list.AutoScrollPosition;
        list.SuspendLayout();
        list.AutoScroll = false;
        try
        {
            // Dispose old rows so repeated refreshes do not leak window handles.
            while (list.Controls.Count > 0)
            {
                var old = list.Controls[0];
                list.Controls.RemoveAt(0);
                old.Dispose();
            }
            rows.Add(new Panel
            {
                Height = P(64),
                Width = 1,
                BackColor = Color.Transparent,
                Margin = Padding.Empty,
                TabStop = false
            });
            list.Controls.AddRange(rows.ToArray());
        }
        finally
        {
            list.AutoScroll = true;
            list.ResumeLayout(true);
        }
        ResizeListRows(list);
        if (scroll.X != 0 || scroll.Y != 0)
            list.AutoScrollPosition = new Point(Math.Abs(scroll.X), Math.Abs(scroll.Y));
    }

    private Label SectionHeading(string label) =>
        new()
        {
            Text = label,
            ForeColor = green,
            BackColor = ink,
            Font = Theme.SectionFont,
            TextAlign = ContentAlignment.MiddleLeft,
            AutoSize = false,
            Size = new Size(Math.Max(RowMinWidth, overviewList.ClientSize.Width - P(50)), P(32)),
            Margin = new Padding(P(4), P(12), P(4), P(4)),
            UseMnemonic = false
        };

    private Control OverviewEmptyRow(string message) =>
        new Label
        {
            Text = message,
            ForeColor = muted,
            BackColor = ink,
            Font = Theme.RowDetailFont,
            TextAlign = ContentAlignment.MiddleLeft,
            AutoSize = false,
            Size = new Size(Math.Max(RowMinWidth, overviewList.ClientSize.Width - P(50)), P(42)),
            Margin = new Padding(P(4), P(2), P(4), P(6)),
            UseMnemonic = false
        };

    private Control MakeNoticeRow(string category, string message, Color accent, bool showBackupButton)
    {
        var background = accent == Theme.Danger ? Theme.DangerBg : Theme.BannerBg;
        var row = new Panel
        {
            Width = Math.Max(RowMinWidth, ClientSize.Width - P(90)),
            Height = P(68),
            BackColor = background,
            Margin = new Padding(0, 0, 0, P(8)),
            Tag = new RowMetrics(0, showBackupButton ? P(194) : P(36)),
            AccessibleName = category,
            AccessibleDescription = message
        };
        row.Paint += (_, e) =>
        {
            using var pen = new Pen(Theme.HighContrast ? accent : Color.FromArgb(150, accent));
            e.Graphics.DrawRectangle(pen, 0, 0, row.Width - 1, row.Height - 1);
            using var bar = new SolidBrush(accent);
            e.Graphics.FillRectangle(bar, 0, 0, Math.Max(1, P(3)), row.Height);
        };
        var categoryLabel = new Label
        {
            Text = category,
            Location = new Point(P(18), P(10)),
            Size = new Size(P(240), P(18)),
            ForeColor = accent,
            BackColor = background,
            Font = Theme.SmallSemiboldFont,
            TextAlign = ContentAlignment.MiddleLeft,
            UseMnemonic = false
        };
        var messageLabel = new Label
        {
            Text = message,
            Tag = "rowDetails",
            Location = new Point(P(18), P(32)),
            Size = new Size(Math.Max(P(200), row.Width - P(194)), P(24)),
            ForeColor = accent,
            BackColor = background,
            Font = Theme.RowDetailFont,
            TextAlign = ContentAlignment.MiddleLeft,
            AutoEllipsis = true,
            UseMnemonic = false
        };
        row.Controls.AddRange([categoryLabel, messageLabel]);
        if (showBackupButton)
        {
            var export = new Button
            {
                Text = "Export Backup",
                Size = new Size(P(140), P(32)),
                Location = new Point(row.Width - P(158), P(18)),
                Anchor = AnchorStyles.Top | AnchorStyles.Right,
                AccessibleName = "Export inventory backup"
            };
            StyleRowButton(export, Theme.Raised, Theme.Text);
            AddFocusCue(export);
            export.Click += (_, _) => ExportBackupFile();
            row.Controls.Add(export);
        }
        return row;
    }

    private static void StyleRowButton(Button button, Color background, Color foreground)
    {
        button.FlatStyle = FlatStyle.Flat;
        button.BackColor = background;
        button.ForeColor = foreground;
        button.Font = Theme.SmallSemiboldFont;
        button.Cursor = Cursors.Hand;
        button.UseMnemonic = false;
        button.UseVisualStyleBackColor = false;
        button.FlatAppearance.BorderColor = Theme.Line;
        button.FlatAppearance.BorderSize = 1;
        button.FlatAppearance.MouseOverBackColor = Theme.Hover;
        button.FlatAppearance.MouseDownBackColor = Theme.Pressed;
    }

    private Control MakeOverviewRow(string category, string title, string details, int quantity, Action<int> changeQuantity, Action edit, Action delete, string rowKey, string? extraText = null, Action? extraAction = null, string? extraText2 = null, Action? extraAction2 = null, double? progressFraction = null, int? lowStockPercent = null)
    {
        var card = Theme.Raised;
        var lowStock = details.StartsWith("LOW STOCK", StringComparison.Ordinal);
        var accent = quantity <= 0 ? Theme.Danger : lowStock ? Theme.ProgressMid : Theme.Accent;
        var row = new Panel
        {
            Width = Math.Max(RowMinWidth, ClientSize.Width - P(90)),
            Height = P(74),
            BackColor = card,
            Margin = new Padding(0, 0, 0, P(8)),
            AccessibleName = title,
            AccessibleDescription = details
        };
        var shift = (extraAction is null ? 0 : P(92)) + (extraAction2 is null ? 0 : P(96));
        row.Tag = new RowMetrics(shift, P(390) + shift);
        PaintCard(row, accent);

        var categoryLabel = new Label
        {
            Text = category,
            Location = new Point(P(18), P(8)),
            Size = new Size(P(90), P(58)),
            ForeColor = accent,
            BackColor = card,
            Font = Theme.SmallSemiboldFont,
            TextAlign = ContentAlignment.MiddleLeft,
            UseMnemonic = false
        };
        var titleLabel = new Label
        {
            Text = title,
            Tag = "rowTitle",
            Location = new Point(P(116), P(8)),
            Size = new Size(Math.Max(P(140), row.Width - P(390) - shift), P(24)),
            ForeColor = text,
            BackColor = card,
            Font = Theme.RowTitleFont,
            TextAlign = ContentAlignment.MiddleLeft,
            AutoEllipsis = true,
            UseCompatibleTextRendering = true,
            UseMnemonic = false
        };
        var detailsLabel = new Label
        {
            Text = details,
            Tag = "rowDetails",
            Location = new Point(P(116), P(31)),
            Size = new Size(Math.Max(P(140), row.Width - P(390) - shift), P(21)),
            ForeColor = muted,
            BackColor = card,
            Font = Theme.RowDetailFont,
            TextAlign = ContentAlignment.MiddleLeft,
            AutoEllipsis = true,
            UseCompatibleTextRendering = true,
            UseMnemonic = false,
            Anchor = AnchorStyles.Top | AnchorStyles.Left | AnchorStyles.Right
        };
        var quantityCombo = new Theme.DarkComboBox
        {
            Name = rowKey + "|qty",
            Location = new Point(row.Width - P(218) - shift, 0),
            Size = new Size(P(64), P(30)),
            Tag = rowKey,
            Anchor = AnchorStyles.Top | AnchorStyles.Right,
            AccessibleName = "Quantity for " + title
        };
        for (var value = 0; value <= 100; value++)
            quantityCombo.Items.Add(value);
        if (quantity > 100)
            quantityCombo.Items.Add(quantity);
        quantityCombo.SelectedItem = quantity;
        quantityCombo.SelectedIndexChanged += (_, _) =>
        {
            if (!synchronizingQuantities && quantityCombo.SelectedItem is int selected && selected != quantity)
                changeQuantity(selected);
        };
        quantityCombo.Top = Math.Max(0, (row.Height - quantityCombo.PreferredHeight) / 2);
        var quantityLabel = new Label
        {
            Text = "Qty",
            Location = new Point(row.Width - P(264) - shift, P(17)),
            Size = new Size(P(40), P(40)),
            ForeColor = muted,
            BackColor = card,
            Font = Theme.RowDetailFont,
            TextAlign = ContentAlignment.MiddleCenter,
            Anchor = AnchorStyles.Top | AnchorStyles.Right,
            UseMnemonic = false
        };
        var editButton = new Button
        {
            Name = rowKey + "|edit",
            Text = "Edit",
            Size = new Size(P(54), P(30)),
            Location = new Point(row.Width - P(140), P(22)),
            Anchor = AnchorStyles.Top | AnchorStyles.Right,
            AccessibleName = "Edit " + title
        };
        StyleRowButton(editButton, card, text);
        AddFocusCue(editButton);
        editButton.Click += (_, _) => edit();
        var deleteButton = new Button
        {
            Name = rowKey + "|delete",
            Text = "Delete",
            Size = new Size(P(64), P(30)),
            Location = new Point(row.Width - P(76), P(22)),
            Anchor = AnchorStyles.Top | AnchorStyles.Right,
            AccessibleName = "Delete " + title
        };
        StyleRowButton(deleteButton, card, Theme.Danger);
        AddFocusCue(deleteButton);
        deleteButton.Click += (_, _) => delete();

        Button? extraButton = null;
        if (extraAction is not null)
        {
            extraButton = new Button
            {
                Name = rowKey + "|extra",
                Text = extraText ?? "",
                Size = new Size(P(80), P(30)),
                Location = new Point(row.Width - P(232), P(22)),
                Anchor = AnchorStyles.Top | AnchorStyles.Right,
                AccessibleName = (extraText ?? "Action") + " " + title
            };
            StyleRowButton(extraButton, card, text);
            AddFocusCue(extraButton);
            extraButton.Click += (_, _) => extraAction();
        }
        Button? extraButton2 = null;
        if (extraAction2 is not null)
        {
            extraButton2 = new Button
            {
                Name = rowKey + "|extra2",
                Text = extraText2 ?? "",
                Size = new Size(P(92), P(30)),
                Location = new Point(row.Width - P(330), P(22)),
                Anchor = AnchorStyles.Top | AnchorStyles.Right,
                AccessibleName = (extraText2 ?? "Action") + " " + title
            };
            StyleRowButton(extraButton2, card, text);
            AddFocusCue(extraButton2);
            extraButton2.Click += (_, _) => extraAction2();
        }

        Panel? progressBar = null;
        if (progressFraction is double fraction)
        {
            progressBar = new Panel
            {
                Location = new Point(P(116), P(58)),
                Size = new Size(Math.Min(P(220), Math.Max(P(80), row.Width - P(390) - shift)), P(4)),
                BackColor = Theme.Track,
                Tag = "progress"
            };
            progressBar.Paint += (_, e) =>
            {
                var ratio = Math.Max(0, Math.Min(1, fraction));
                if (ratio <= 0) return;
                var lowThreshold = Math.Max(0.01, (lowStockPercent ?? settings.FilamentRemainingPercent) / 100.0);
                var color = ratio <= lowThreshold
                    ? Theme.Danger
                    : ratio <= 0.5 ? Theme.ProgressMid : green;
                using var brush = new SolidBrush(color);
                e.Graphics.FillRectangle(brush, 0, 0, Math.Max(1, (int)Math.Round(progressBar.Width * ratio)), progressBar.Height);
            };
        }

        // Add in visual left-to-right order so Tab moves through the row logically.
        row.Controls.AddRange([categoryLabel, titleLabel, detailsLabel, quantityLabel, quantityCombo]);
        if (extraButton2 is not null) row.Controls.Add(extraButton2);
        if (extraButton is not null) row.Controls.Add(extraButton);
        row.Controls.AddRange([editButton, deleteButton]);
        if (progressBar is not null) row.Controls.Add(progressBar);

        void EditOnDoubleClick(Control control) => control.DoubleClick += (_, _) => edit();
        EditOnDoubleClick(row);
        EditOnDoubleClick(categoryLabel);
        EditOnDoubleClick(titleLabel);
        EditOnDoubleClick(detailsLabel);
        if (progressBar is not null) EditOnDoubleClick(progressBar);
        return row;
    }

    // The card lists are plain scrolling panels laid out manually. A manual
    // top-down pass guarantees rows always fit the viewport width, so a
    // vertical scrollbar never brings a horizontal one along with it.
    private void ResizeListRows(Panel list)
    {
        if (list.Controls.Count == 0) return;
        list.SuspendLayout();
        try
        {
            // Reserve the vertical scrollbar width while it is still hidden so
            // rows fit the instant it appears; once visible ClientSize already
            // excludes it.
            var reserve = list.VerticalScroll.Visible ? 0 : SystemInformation.VerticalScrollBarWidth;
            var width = Math.Max(RowMinWidth, list.ClientSize.Width - reserve - list.Padding.Horizontal - P(8));
            var y = list.Padding.Top;
            foreach (Control control in list.Controls)
            {
                var margin = control.Margin;
                control.SetBounds(list.Padding.Left + margin.Left, y + margin.Top, width, control.Height);
                if (control is Panel row && row.Tag is RowMetrics metrics)
                {
                    foreach (Control child in row.Controls)
                    {
                        if (child is Label label && (Equals(label.Tag, "rowTitle") || Equals(label.Tag, "rowDetails")))
                            label.Width = Math.Max(P(140), row.Width - metrics.Right);
                        else if (child is Panel bar && Equals(bar.Tag, "progress"))
                            bar.Width = Math.Min(P(220), Math.Max(P(80), row.Width - metrics.Right));
                    }
                }
                y += margin.Top + control.Height + margin.Bottom;
            }
            list.AutoScrollMinSize = new Size(0, y + list.Padding.Bottom);
        }
        finally
        {
            list.ResumeLayout(true);
        }
        // An extra layout pass makes the panel drop a horizontal scrollbar that
        // WinForms may have latched on while the rows were still being built.
        list.PerformLayout();
    }

    private void SyncQuantityDropdowns(string rowKey, int quantity)
    {
        synchronizingQuantities = true;
        try
        {
            foreach (var list in new[] { filamentCards, resinCards, nozzleCards, overviewList, shoppingCards })
                foreach (Control row in list.Controls)
                    foreach (Control child in row.Controls)
                        if (child is ComboBox combo && Equals(combo.Tag, rowKey))
                            combo.SelectedItem = quantity;
        }
        finally
        {
            synchronizingQuantities = false;
        }
    }

    private void SaveAndRefreshFilament()
    {
        if (!SaveDataOnly()) return;
        RefreshFilamentViews();
    }

    private void RefreshFilamentViews()
    {
        dirtyPages.Add(filamentPage);
        dirtyPages.Add(overviewPage);
        RefreshVisiblePage();
    }

    private void SaveAndRefreshResin()
    {
        if (!SaveDataOnly()) return;
        RefreshResinViews();
    }

    private void RefreshResinViews()
    {
        dirtyPages.Add(resinPage);
        dirtyPages.Add(overviewPage);
        RefreshVisiblePage();
    }

    private void SaveAndRefreshNozzles()
    {
        if (!SaveDataOnly()) return;
        RefreshNozzleViews();
    }

    private void RefreshNozzleViews()
    {
        dirtyPages.Add(nozzlePage);
        dirtyPages.Add(overviewPage);
        RefreshVisiblePage();
    }

    private void RefreshShoppingViews()
    {
        dirtyPages.Add(shoppingPage);
        RefreshVisiblePage();
    }

    private void SaveAndRefreshShopping()
    {
        if (!SaveDataOnly()) return;
        RefreshShoppingViews();
    }
}
