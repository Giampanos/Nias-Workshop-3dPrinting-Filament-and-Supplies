using System;
using System.Collections.Generic;
using System.Drawing;
using System.Globalization;
using System.Linq;
using System.Windows.Forms;

namespace NiasWorkshop;

public sealed partial class MainForm
{
    private void RefreshViews()
    {
        dirtyPages.Add(filamentPage);
        dirtyPages.Add(nozzlePage);
        dirtyPages.Add(overviewPage);
        dirtyPages.Add(shoppingPage);
        dirtyPages.Add(historyPage);
        RefreshVisiblePage();
    }

    private void RefreshVisiblePage()
    {
        var focusName = ActiveControl?.Name;
        var page = mainTabs.SelectedTab;
        if (page is not null && dirtyPages.Remove(page))
        {
            if (page == filamentPage) PopulateFilamentCards(filamentCards);
            else if (page == nozzlePage) PopulateNozzleCards(nozzleCards);
            else if (page == overviewPage) PopulateOverviewList();
            else if (page == shoppingPage) PopulateShoppingCards();
            else if (page == historyPage) PopulateHistoryCards();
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

    private void PopulateFilamentCards(FlowLayoutPanel cards)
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

    private void PopulateNozzleCards(FlowLayoutPanel cards)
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
        var purchaseCount = HistoryOperations.PurchaseCount(data);
        rows.Add(MakeHistoryRow("SPEND",
            $"{HistoryOperations.TotalPurchaseSpend(data):0.00} recorded purchase spend",
            $"{purchaseCount} purchase event{(purchaseCount == 1 ? "" : "s")} in history"));

        rows.Add(SectionHeading("FILAMENT USED PER MONTH"));
        if (usageByMonth.Count == 0) rows.Add(OverviewEmptyRow("No filament usage events recorded yet"));
        foreach (var month in usageByMonth.Take(12))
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

        rows.Add(SectionHeading("RECENTLY FINISHED SPOOLS"));
        var finished = HistoryOperations.RecentFinishedSpools(data, 10);
        if (finished.Count == 0) rows.Add(OverviewEmptyRow("No finished spools recorded yet"));
        foreach (var entry in finished)
            rows.Add(MakeHistoryRow("FINISHED", entry.Summary, HistoryDetails(entry)));

        rows.Add(SectionHeading("RECENT ACTIVITY"));
        var recent = HistoryOperations.RecentEvents(data, 30);
        if (recent.Count == 0) rows.Add(OverviewEmptyRow("No history events recorded yet"));
        foreach (var entry in recent)
            rows.Add(MakeHistoryRow(HistoryEventLabel(entry.EventType), entry.Summary, HistoryDetails(entry)));
        ReplaceListRows(historyCards, rows);
    }

    private static string HistoryEventLabel(string? eventType) => (eventType ?? "").Trim().ToUpperInvariant() switch
    {
        "SPOOLFINISHED" => "FINISHED",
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
        else if (string.Equals(entry.EventType, HistoryOperations.TypePurchase, StringComparison.OrdinalIgnoreCase))
            details += $"  ·  qty {entry.Quantity}  ·  {entry.Amount:0.00}";
        if (!string.IsNullOrWhiteSpace(entry.Notes)) details += "  ·  " + entry.Notes;
        return details;
    }

    private Control MakeHistoryRow(string category, string title, string details)
    {
        var row = new Panel
        {
            Width = Math.Max(700, ClientSize.Width - 90),
            Height = 68,
            BackColor = ink,
            Margin = new Padding(4, 0, 4, 0),
            Tag = "history",
            AccessibleName = title,
            AccessibleDescription = details
        };
        row.Paint += (_, e) =>
        {
            using var pen = new Pen(line);
            e.Graphics.DrawLine(pen, 0, row.Height - 1, row.Width, row.Height - 1);
        };
        var categoryLabel = new Label
        {
            Text = category,
            Location = new Point(12, 5),
            Size = new Size(100, 58),
            ForeColor = green,
            Font = fontEyebrow,
            TextAlign = ContentAlignment.MiddleLeft
        };
        var titleLabel = new Label
        {
            Text = title,
            Location = new Point(122, 3),
            Size = new Size(Math.Max(140, row.Width - 154), 26),
            ForeColor = text,
            Font = fontRowTitle,
            TextAlign = ContentAlignment.MiddleLeft,
            AutoEllipsis = true,
            UseCompatibleTextRendering = true
        };
        var detailsLabel = new Label
        {
            Text = details,
            Location = new Point(122, 29),
            Size = new Size(Math.Max(140, row.Width - 154), 22),
            ForeColor = muted,
            Font = fontRowDetail,
            TextAlign = ContentAlignment.MiddleLeft,
            AutoEllipsis = true,
            UseCompatibleTextRendering = true,
            Anchor = AnchorStyles.Top | AnchorStyles.Left | AnchorStyles.Right
        };
        row.Controls.AddRange([categoryLabel, titleLabel, detailsLabel]);
        return row;
    }

    private bool IsLowStock(Spool spool) => settings.IsLowStock(spool);
    private bool IsLowStock(NozzleStock nozzle) => settings.IsLowStock(nozzle);

    private static double SpoolProgress(Spool spool) =>
        spool.SpoolWeightGrams <= 0 ? 0 : Math.Max(0, Math.Min(1, (double)SpoolInventory.OpenRemaining(spool) / spool.SpoolWeightGrams));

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

    private string NozzleDetails(NozzleStock nozzle)
    {
        var details = $"{nozzle.Diameter}  ·  {nozzle.Material}";
        if (nozzle.PricePerUnit > 0) details += $"  ·  {nozzle.PricePerUnit:0.00} each";
        if (IsLowStock(nozzle)) details = "LOW STOCK  ·  " + details;
        return details;
    }

    private static void ReplaceListRows(FlowLayoutPanel list, List<Control> rows)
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
                Height = 72,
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
        new() { Text = label, ForeColor = muted, BackColor = ink, Font = fontSection, TextAlign = ContentAlignment.MiddleLeft, AutoSize = false, Size = new Size(Math.Max(700, overviewList.ClientSize.Width - 40), 34), Margin = new Padding(4, 8, 4, 2) };

    private Control OverviewEmptyRow(string message) =>
        new Label { Text = message, ForeColor = muted, BackColor = ink, Font = fontEmpty, TextAlign = ContentAlignment.MiddleLeft, AutoSize = false, Size = new Size(Math.Max(700, overviewList.ClientSize.Width - 40), 38), Margin = new Padding(8, 0, 4, 0) };

    private Control MakeNoticeRow(string category, string message, Color accent, bool showBackupButton)
    {
        var row = new Panel
        {
            Width = Math.Max(700, ClientSize.Width - 90),
            Height = 62,
            BackColor = panelRaised,
            Margin = new Padding(4, 6, 4, 6),
            AccessibleName = category,
            AccessibleDescription = message
        };
        var categoryLabel = new Label
        {
            Text = category,
            Location = new Point(14, 8),
            Size = new Size(150, 18),
            ForeColor = accent,
            Font = fontEyebrow,
            TextAlign = ContentAlignment.MiddleLeft
        };
        var messageLabel = new Label
        {
            Text = message,
            Location = new Point(14, 27),
            Size = new Size(Math.Max(200, row.Width - 210), 28),
            ForeColor = text,
            Font = fontRowDetail,
            TextAlign = ContentAlignment.MiddleLeft,
            AutoEllipsis = true,
            UseCompatibleTextRendering = true,
            Anchor = AnchorStyles.Top | AnchorStyles.Left | AnchorStyles.Right
        };
        row.Controls.AddRange([categoryLabel, messageLabel]);
        if (showBackupButton)
        {
            var export = new Button
            {
                Text = "Export backup…",
                Size = new Size(140, 30),
                Location = new Point(row.Width - 154, 16),
                BackColor = panel,
                ForeColor = text,
                FlatStyle = FlatStyle.Flat,
                Font = fontRowButton,
                Cursor = Cursors.Hand,
                Anchor = AnchorStyles.Top | AnchorStyles.Right,
                AccessibleName = "Export inventory backup"
            };
            export.FlatAppearance.BorderColor = line;
            AddFocusCue(export);
            export.Click += (_, _) => ExportBackupFile();
            row.Controls.Add(export);
        }
        return row;
    }

    private Control MakeOverviewRow(string category, string title, string details, int quantity, Action<int> changeQuantity, Action edit, Action delete, string rowKey, string? extraText = null, Action? extraAction = null, string? extraText2 = null, Action? extraAction2 = null, double? progressFraction = null)
    {
        var row = new Panel
        {
            Width = Math.Max(700, ClientSize.Width - 90),
            Height = 68,
            BackColor = ink,
            Margin = new Padding(4, 0, 4, 0),
            AccessibleName = title,
            AccessibleDescription = details
        };
        var shift = (extraAction is null ? 0 : 92) + (extraAction2 is null ? 0 : 96);
        row.Tag = shift;
        row.Paint += (_, e) =>
        {
            using var pen = new Pen(line);
            e.Graphics.DrawLine(pen, 0, row.Height - 1, row.Width, row.Height - 1);
        };

        var categoryLabel = new Label
        {
            Text = category,
            Location = new Point(12, 5),
            Size = new Size(100, 58),
            ForeColor = green,
            Font = fontEyebrow,
            TextAlign = ContentAlignment.MiddleLeft
        };
        var titleLabel = new Label
        {
            Text = title,
            Location = new Point(122, 3),
            Size = new Size(Math.Max(140, row.Width - 390 - shift), 26),
            ForeColor = text,
            Font = fontRowTitle,
            TextAlign = ContentAlignment.MiddleLeft,
            AutoEllipsis = true,
            UseCompatibleTextRendering = true
        };
        var detailsLabel = new Label
        {
            Text = details,
            Location = new Point(122, 29),
            Size = new Size(Math.Max(140, row.Width - 390 - shift), 22),
            ForeColor = muted,
            Font = fontRowDetail,
            TextAlign = ContentAlignment.MiddleLeft,
            AutoEllipsis = true,
            UseCompatibleTextRendering = true,
            Anchor = AnchorStyles.Top | AnchorStyles.Left | AnchorStyles.Right
        };
        var quantityCombo = new ComboBox
        {
            Name = rowKey + "|qty",
            Location = new Point(row.Width - 218 - shift, 19),
            Size = new Size(64, 30),
            Tag = rowKey,
            DropDownStyle = ComboBoxStyle.DropDownList,
            BackColor = panelRaised,
            ForeColor = text,
            Font = fontRowQuantity,
            Anchor = AnchorStyles.Top | AnchorStyles.Right,
            IntegralHeight = true,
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
        var quantityLabel = new Label
        {
            Text = "Qty",
            Location = new Point(row.Width - 264 - shift, 14),
            Size = new Size(40, 40),
            ForeColor = muted,
            Font = fontRowDetail,
            TextAlign = ContentAlignment.MiddleCenter,
            Anchor = AnchorStyles.Top | AnchorStyles.Right
        };
        var editButton = new Button
        {
            Name = rowKey + "|edit",
            Text = "Edit",
            Size = new Size(54, 30),
            Location = new Point(row.Width - 140, 19),
            BackColor = panelRaised,
            ForeColor = text,
            FlatStyle = FlatStyle.Flat,
            Font = fontRowButton,
            Cursor = Cursors.Hand,
            Anchor = AnchorStyles.Top | AnchorStyles.Right,
            AccessibleName = "Edit " + title
        };
        editButton.FlatAppearance.BorderColor = line;
        AddFocusCue(editButton);
        editButton.Click += (_, _) => edit();
        var deleteButton = new Button
        {
            Name = rowKey + "|delete",
            Text = "Delete",
            Size = new Size(64, 30),
            Location = new Point(row.Width - 76, 19),
            BackColor = panelRaised,
            ForeColor = Theme.Danger,
            FlatStyle = FlatStyle.Flat,
            Font = fontRowButton,
            Cursor = Cursors.Hand,
            Anchor = AnchorStyles.Top | AnchorStyles.Right,
            AccessibleName = "Delete " + title
        };
        deleteButton.FlatAppearance.BorderColor = line;
        AddFocusCue(deleteButton);
        deleteButton.Click += (_, _) => delete();

        Button? extraButton = null;
        if (extraAction is not null)
        {
            extraButton = new Button
            {
                Name = rowKey + "|extra",
                Text = extraText ?? "",
                Size = new Size(80, 30),
                Location = new Point(row.Width - 232, 19),
                BackColor = panelRaised,
                ForeColor = text,
                FlatStyle = FlatStyle.Flat,
                Font = fontRowButton,
                Cursor = Cursors.Hand,
                Anchor = AnchorStyles.Top | AnchorStyles.Right,
                AccessibleName = (extraText ?? "Action") + " " + title
            };
            extraButton.FlatAppearance.BorderColor = line;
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
                Size = new Size(92, 30),
                Location = new Point(row.Width - 330, 19),
                BackColor = panelRaised,
                ForeColor = text,
                FlatStyle = FlatStyle.Flat,
                Font = fontRowButton,
                Cursor = Cursors.Hand,
                Anchor = AnchorStyles.Top | AnchorStyles.Right,
                AccessibleName = (extraText2 ?? "Action") + " " + title
            };
            extraButton2.FlatAppearance.BorderColor = line;
            AddFocusCue(extraButton2);
            extraButton2.Click += (_, _) => extraAction2();
        }

        Panel? progressBar = null;
        if (progressFraction is double fraction)
        {
            progressBar = new Panel
            {
                Location = new Point(122, 54),
                Size = new Size(Math.Min(220, Math.Max(80, row.Width - 390 - shift)), 5),
                BackColor = panelRaised,
                Tag = "progress"
            };
            progressBar.Paint += (_, e) =>
            {
                var ratio = Math.Max(0, Math.Min(1, fraction));
                if (ratio <= 0) return;
                var lowThreshold = Math.Max(0.01, settings.FilamentRemainingPercent / 100.0);
                var color = ratio <= lowThreshold
                    ? Theme.Danger
                    : ratio <= 0.5 ? Theme.ProgressMid : green;
                using var brush = new SolidBrush(color);
                e.Graphics.FillRectangle(brush, 0, 0, Math.Max(1, (int)Math.Round(progressBar.Width * ratio)), progressBar.Height);
            };
        }

        row.Controls.AddRange([categoryLabel, titleLabel, detailsLabel, quantityLabel, quantityCombo, editButton, deleteButton]);
        if (extraButton is not null) row.Controls.Add(extraButton);
        if (extraButton2 is not null) row.Controls.Add(extraButton2);
        if (progressBar is not null) row.Controls.Add(progressBar);

        void EditOnDoubleClick(Control control) => control.DoubleClick += (_, _) => edit();
        EditOnDoubleClick(row);
        EditOnDoubleClick(categoryLabel);
        EditOnDoubleClick(titleLabel);
        EditOnDoubleClick(detailsLabel);
        if (progressBar is not null) EditOnDoubleClick(progressBar);
        return row;
    }

    private static void ResizeListRows(FlowLayoutPanel list)
    {
        var width = Math.Max(700, list.ClientSize.Width - list.Padding.Horizontal - 8);
        foreach (Control control in list.Controls)
        {
            control.Width = width;
            if (control is Panel row)
            {
                if (row.Tag is int value)
                {
                    foreach (Control child in row.Controls)
                    {
                        if (child is Label label && (label.Location.Y == 3 || label.Location.Y == 29))
                            label.Width = Math.Max(140, row.Width - 390 - value);
                        else if (child is Panel bar && Equals(bar.Tag, "progress"))
                            bar.Width = Math.Min(220, Math.Max(80, row.Width - 390 - value));
                    }
                }
                else
                {
                    foreach (Control child in row.Controls)
                    {
                        if (child is Label label && (label.Location.Y == 3 || label.Location.Y == 29))
                            label.Width = Math.Max(140, row.Width - 154);
                    }
                }
            }
        }
    }

    private void SyncQuantityDropdowns(string rowKey, int quantity)
    {
        synchronizingQuantities = true;
        try
        {
            foreach (var list in new[] { filamentCards, nozzleCards, overviewList, shoppingCards })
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
