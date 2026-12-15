using System;
using System.Collections.Generic;
using System.Drawing;
using System.Globalization;
using System.IO;
using System.Linq;
using System.Text;
using System.Windows.Forms;

namespace NiasWorkshop;

public sealed class MainForm : Form
{
    private const double LowStockRemainingRatio = 0.2;
    private const int MaxUndoDepth = 20;
    private InventoryData data = new();
    private readonly TabControl mainTabs = new();
    private Button? undoButton;
    private readonly ToolTip tooltips = new();
    private readonly List<UndoEntry> undoStack = new();
    private readonly TextBox searchBox = new();
    private readonly ComboBox sortCombo = new();
    private readonly ComboBox viewCombo = new();
    private readonly System.Windows.Forms.Timer searchTimer = new() { Interval = 180 };
    private readonly Panel contentHost = new();
    private readonly TabPage overviewPage = new("Overview");
    private readonly TabPage filamentPage = new("Filament");
    private readonly TabPage nozzlePage = new("Nozzles");
    private readonly TabPage shoppingPage = new("Shopping list");
    private readonly FlowLayoutPanel filamentCards = new();
    private readonly FlowLayoutPanel nozzleCards = new();
    private readonly FlowLayoutPanel overviewList = new();
    private readonly FlowLayoutPanel shoppingCards = new();
    private readonly Label status = new();
    private bool synchronizingQuantities;
    private readonly Color ink = Color.FromArgb(12, 12, 13);
    private readonly Color panel = Color.FromArgb(23, 23, 25);
    private readonly Color panelRaised = Color.FromArgb(39, 39, 42);
    private readonly Color line = Color.FromArgb(58, 58, 62);
    private readonly Color text = Color.FromArgb(246, 246, 247);
    private readonly Color muted = Color.FromArgb(157, 157, 163);
    private readonly Color green = Color.FromArgb(247, 247, 248);
    private readonly Font fontEyebrow = new("Segoe UI", 7.5f, FontStyle.Bold);
    private readonly Font fontRowTitle = new("Segoe UI", 9, FontStyle.Bold);
    private readonly Font fontRowDetail = new("Segoe UI", 8.5f);
    private readonly Font fontRowQuantity = new("Segoe UI", 9);
    private readonly Font fontRowButton = new("Segoe UI", 8);
    private readonly Font fontSection = new("Segoe UI", 9, FontStyle.Bold);
    private readonly Font fontEmpty = new("Segoe UI", 9);

    private sealed class UndoEntry
    {
        public string Label { get; set; } = "";
        public InventoryData Data { get; set; } = new();
    }

    public MainForm()
    {
        var loaded = EmbeddedStore.LoadWithStatus();
        data = loaded.Data;
        Text = "Nias Workshop 3D Printing Filament & Supplies";
        Icon = Icon.ExtractAssociatedIcon(Application.ExecutablePath) ?? SystemIcons.Application;
        MinimumSize = new Size(900, 600);
        Size = new Size(1120, 740);
        StartPosition = FormStartPosition.CenterScreen;
        BackColor = ink;
        Font = new Font("Segoe UI", 9.5f);
        ForeColor = text;
        DoubleBuffered = true;
        BuildUi();
        RefreshViews();
        Shown += (_, _) => CheckInventoryStreams(loaded);
    }

    private void CheckInventoryStreams(EmbeddedStore.LoadResult loaded)
    {
        if (loaded.HasInventoryStreams)
        {
            InventoryMemory.SaveRemembered(data, loaded.Generation);
            return;
        }
        var currentPath = Application.ExecutablePath;
        var remembered = InventoryMemory.Load();
        if (remembered is null || !InventoryWarning.ShouldWarn(false, data, currentPath, remembered)) return;
        InventoryMemory.SaveWarningShown(currentPath);

        var parts = new List<string>();
        if (remembered.FilamentCount > 0)
            parts.Add(remembered.FilamentCount + (remembered.FilamentCount == 1 ? " filament entry" : " filament entries"));
        if (remembered.NozzleCount > 0)
            parts.Add(remembered.NozzleCount + (remembered.NozzleCount == 1 ? " nozzle entry" : " nozzle entries"));
        if (remembered.ShoppingCount > 0)
            parts.Add(remembered.ShoppingCount + (remembered.ShoppingCount == 1 ? " shopping item" : " shopping items"));
        var summary = parts.Count > 0 ? string.Join(", ", parts) : "inventory data";

        MessageBox.Show(this,
            "This EXE currently has no attached inventory data.\n\n" +
            $"Nias Workshop last saw inventory at:\n{remembered.LastPath}\n({summary})\n\n" +
            "If you copied or replaced this EXE, Windows may have left its inventory data streams behind. " +
            "Open the original EXE from that location, or use Import backup… on the Overview tab to restore a backup file you exported earlier.\n\n" +
            "If this is a new empty inventory, you can ignore this message.",
            "Inventory data not found", MessageBoxButtons.OK, MessageBoxIcon.Warning);
    }

    private void BuildUi()
    {
        var header = new Panel { Dock = DockStyle.Top, Height = 92, BackColor = panel, Padding = new Padding(24, 12, 20, 10) };
        var mark = new Label { Text = "N", ForeColor = ink, BackColor = green, Font = new Font("Segoe UI", 16, FontStyle.Bold), TextAlign = ContentAlignment.MiddleCenter, Size = new Size(42, 42), Location = new Point(22, 25) };
        MakeRounded(mark, 12);
        var title = new Label { Text = "Nias Workshop", ForeColor = text, Font = new Font("Segoe UI Semibold", 17, FontStyle.Bold), AutoSize = true, Location = new Point(76, 14) };
        var sub = new Label { Text = "3D PRINTING FILAMENT & SUPPLIES", ForeColor = muted, Font = new Font("Segoe UI", 8, FontStyle.Bold), AutoSize = true, Location = new Point(78, 62) };
        header.Controls.AddRange([mark, title, sub]);

        contentHost.Dock = DockStyle.Fill;
        contentHost.BackColor = ink;
        mainTabs.Dock = DockStyle.Fill;
        mainTabs.Appearance = TabAppearance.FlatButtons;
        mainTabs.SizeMode = TabSizeMode.Fixed;
        mainTabs.ItemSize = new Size(0, 1);
        mainTabs.Padding = Point.Empty;
        foreach (var page in new[] { filamentPage, nozzlePage, overviewPage, shoppingPage })
        {
            page.BackColor = ink;
            page.ForeColor = text;
            mainTabs.TabPages.Add(page);
        }
        contentHost.Controls.Add(mainTabs);
        var navigation = new Panel { Dock = DockStyle.Top, Height = 50, BackColor = ink, Padding = new Padding(12, 4, 12, 4) };
        var primaryNavigation = new FlowLayoutPanel { Dock = DockStyle.Left, Width = 540, BackColor = ink, WrapContents = false };
        var filamentTabButton = MakeTabButton("Filament", filamentPage);
        var nozzleTabButton = MakeTabButton("Nozzles", nozzlePage);
        var overviewTabButton = MakeTabButton("Overview", overviewPage);
        primaryNavigation.Controls.AddRange([filamentTabButton, nozzleTabButton, overviewTabButton]);
        undoButton = MakeSecondaryButton("Undo", (_, _) => UndoLastAction());
        undoButton.AutoSize = false;
        undoButton.Size = new Size(86, 40);
        undoButton.Margin = new Padding(12, 0, 5, 0);
        undoButton.Enabled = false;
        primaryNavigation.Controls.Add(undoButton);
        var shoppingTabButton = MakeTabButton("Shopping list", shoppingPage);
        shoppingTabButton.Dock = DockStyle.Right;
        navigation.Controls.Add(primaryNavigation);
        navigation.Controls.Add(shoppingTabButton);

        var filterBar = new FlowLayoutPanel { Dock = DockStyle.Bottom, Height = 46, Padding = new Padding(16, 4, 8, 2), BackColor = ink, WrapContents = false };
        var searchLabel = new Label { Text = "Search", ForeColor = muted, Font = fontRowDetail, AutoSize = true, Margin = new Padding(4, 13, 2, 0) };
        searchBox.Width = 190;
        searchBox.Margin = new Padding(0, 9, 12, 0);
        searchBox.BackColor = panelRaised;
        searchBox.ForeColor = text;
        searchBox.BorderStyle = BorderStyle.FixedSingle;
        searchBox.Font = fontRowQuantity;
        var sortLabel = new Label { Text = "Sort", ForeColor = muted, Font = fontRowDetail, AutoSize = true, Margin = new Padding(4, 13, 2, 0) };
        sortCombo.DropDownStyle = ComboBoxStyle.DropDownList;
        sortCombo.Width = 160;
        sortCombo.Margin = new Padding(0, 7, 12, 0);
        sortCombo.BackColor = panelRaised;
        sortCombo.ForeColor = text;
        sortCombo.FlatStyle = FlatStyle.Flat;
        sortCombo.Font = fontRowQuantity;
        sortCombo.Items.AddRange(new object[] { "Brand (A–Z)", "Type (A–Z)", "Quantity (high–low)", "Quantity (low–high)", "Recently added" });
        sortCombo.SelectedIndex = 0;
        var viewLabel = new Label { Text = "Show", ForeColor = muted, Font = fontRowDetail, AutoSize = true, Margin = new Padding(4, 13, 2, 0) };
        viewCombo.DropDownStyle = ComboBoxStyle.DropDownList;
        viewCombo.Width = 160;
        viewCombo.Margin = new Padding(0, 7, 12, 0);
        viewCombo.BackColor = panelRaised;
        viewCombo.ForeColor = text;
        viewCombo.FlatStyle = FlatStyle.Flat;
        viewCombo.Font = fontRowQuantity;
        viewCombo.Items.AddRange(new object[] { "In stock", "Empty / used up", "All items" });
        viewCombo.SelectedIndex = 0;
        filterBar.Controls.AddRange(new Control[] { searchLabel, searchBox, sortLabel, sortCombo, viewLabel, viewCombo });
        searchBox.TextChanged += (_, _) => { searchTimer.Stop(); searchTimer.Start(); };
        searchTimer.Tick += (_, _) => { searchTimer.Stop(); RefreshViews(); };
        sortCombo.SelectedIndexChanged += (_, _) => { if (sortCombo.SelectedIndex >= 0) RefreshViews(); };
        viewCombo.SelectedIndexChanged += (_, _) => { if (viewCombo.SelectedIndex >= 0) RefreshViews(); };
        FormClosed += (_, _) => searchTimer.Stop();

        var topArea = new Panel { Dock = DockStyle.Top, Height = 96, BackColor = ink };
        topArea.Controls.Add(filterBar);
        topArea.Controls.Add(navigation);
        contentHost.Controls.Add(topArea);
        void UpdateNavigation()
        {
            foreach (var (button, page) in new[]
            {
                (filamentTabButton, filamentPage),
                (nozzleTabButton, nozzlePage),
                (overviewTabButton, overviewPage),
                (shoppingTabButton, shoppingPage)
            })
            {
                var active = mainTabs.SelectedTab == page;
                button.BackColor = active ? text : panelRaised;
                button.ForeColor = active ? ink : muted;
                button.Font = new Font("Segoe UI", 9, active ? FontStyle.Bold : FontStyle.Regular);
            }
        }
        mainTabs.SelectedIndexChanged += (_, _) => UpdateNavigation();
        UpdateNavigation();

        SetupCards(filamentCards);
        SetupCards(nozzleCards);
        SetupCards(overviewList);
        filamentCards.FlowDirection = FlowDirection.TopDown;
        filamentCards.WrapContents = false;
        filamentCards.SizeChanged += (_, _) => ResizeListRows(filamentCards);
        nozzleCards.FlowDirection = FlowDirection.TopDown;
        nozzleCards.WrapContents = false;
        nozzleCards.SizeChanged += (_, _) => ResizeListRows(nozzleCards);
        overviewList.FlowDirection = FlowDirection.TopDown;
        overviewList.WrapContents = false;
        overviewList.SizeChanged += (_, _) => ResizeListRows(overviewList);
        SetupCards(shoppingCards);
        shoppingCards.FlowDirection = FlowDirection.TopDown;
        shoppingCards.WrapContents = false;
        shoppingCards.SizeChanged += (_, _) => ResizeListRows(shoppingCards);
        var filamentToolbar = new FlowLayoutPanel { Dock = DockStyle.Top, Height = 58, Padding = new Padding(16, 10, 8, 4), BackColor = ink };
        filamentToolbar.Controls.Add(MakeButton("＋  Add filament", (_, _) => AddSpool()));
        filamentPage.Controls.Add(filamentCards);
        filamentPage.Controls.Add(filamentToolbar);
        var nozzleToolbar = new FlowLayoutPanel { Dock = DockStyle.Top, Height = 58, Padding = new Padding(16, 10, 8, 4), BackColor = ink };
        nozzleToolbar.Controls.Add(MakeButton("＋  Add nozzle", (_, _) => AddNozzle()));
        nozzlePage.Controls.Add(nozzleCards);
        nozzlePage.Controls.Add(nozzleToolbar);

        var overviewToolbar = new FlowLayoutPanel { Dock = DockStyle.Top, Height = 58, Padding = new Padding(16, 10, 8, 4), BackColor = ink };
        overviewToolbar.Controls.Add(MakeButton("Export list", (_, _) => ExportOverviewList()));
        overviewToolbar.Controls.Add(MakeSecondaryButton("Backups…", (_, _) => OpenBackups()));
        overviewToolbar.Controls.Add(MakeSecondaryButton("Export backup…", (_, _) => ExportBackupFile()));
        overviewToolbar.Controls.Add(MakeSecondaryButton("Import backup…", (_, _) => ImportBackupFile()));
        overviewToolbar.Controls.Add(MakeSecondaryButton("Add low-stock to list", (_, _) => AddLowStockToShoppingList()));
        overviewPage.Controls.Add(overviewList);
        overviewPage.Controls.Add(overviewToolbar);

        var shoppingToolbar = new FlowLayoutPanel { Dock = DockStyle.Top, Height = 58, Padding = new Padding(16, 10, 8, 4), BackColor = ink };
        shoppingToolbar.Controls.Add(MakeButton("＋  Add shopping item", (_, _) => AddShoppingItem()));
        var clearShoppingButton = MakeSecondaryButton("Clear all", (_, _) => ClearShoppingList());
        clearShoppingButton.ForeColor = Color.FromArgb(235, 146, 146);
        shoppingToolbar.Controls.Add(clearShoppingButton);
        shoppingPage.Controls.Add(shoppingCards);
        shoppingPage.Controls.Add(shoppingToolbar);

        status.Text = "●  INVENTORY SAVED WITH THIS APP";
        status.Dock = DockStyle.Fill;
        status.Height = 30;
        status.Padding = new Padding(18, 5, 0, 0);
        status.ForeColor = muted;
        status.BackColor = panel;

        var rootLayout = new TableLayoutPanel
        {
            Dock = DockStyle.Fill,
            ColumnCount = 1,
            RowCount = 3,
            BackColor = ink,
            Margin = Padding.Empty,
            Padding = Padding.Empty
        };
        rootLayout.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 100));
        rootLayout.RowStyles.Add(new RowStyle(SizeType.Absolute, 92));
        rootLayout.RowStyles.Add(new RowStyle(SizeType.Percent, 100));
        rootLayout.RowStyles.Add(new RowStyle(SizeType.Absolute, 30));
        header.Dock = DockStyle.Fill;
        contentHost.Dock = DockStyle.Fill;
        rootLayout.Controls.Add(header, 0, 0);
        rootLayout.Controls.Add(contentHost, 0, 1);
        rootLayout.Controls.Add(status, 0, 2);
        Controls.Add(rootLayout);
        UpdateUndoButton();
    }

    private Button MakeButton(string text, EventHandler click)
    {
        var button = new Button { Text = text, AutoSize = true, Height = 40, FlatStyle = FlatStyle.Flat, BackColor = green, ForeColor = ink, Font = new Font("Segoe UI", 9, FontStyle.Bold), Margin = new Padding(4, 2, 8, 2), Cursor = Cursors.Hand, Padding = new Padding(12, 0, 12, 0) };
        button.FlatAppearance.BorderSize = 0;
        button.FlatAppearance.MouseOverBackColor = Color.White;
        MakeRounded(button, 18);
        button.Click += click;
        return button;
    }

    private Button MakeTabButton(string text, TabPage page)
    {
        var button = new Button
        {
            Text = text,
            Size = new Size(text == "Shopping list" ? 144 : 124, 40),
            FlatStyle = FlatStyle.Flat,
            BackColor = panelRaised,
            ForeColor = muted,
            Font = new Font("Segoe UI", 9),
            Margin = new Padding(3, 0, 5, 0),
            Cursor = Cursors.Hand
        };
        button.FlatAppearance.BorderColor = line;
        button.FlatAppearance.MouseOverBackColor = Color.FromArgb(52, 52, 56);
        MakeRounded(button, 12);
        button.Click += (_, _) => mainTabs.SelectedTab = page;
        return button;
    }

    private Button MakeSecondaryButton(string text, EventHandler click)
    {
        var button = new Button { Text = text, AutoSize = true, Height = 40, FlatStyle = FlatStyle.Flat, BackColor = panelRaised, ForeColor = this.text, Font = new Font("Segoe UI", 9, FontStyle.Regular), Margin = new Padding(4, 2, 8, 2), Cursor = Cursors.Hand, Padding = new Padding(12, 0, 12, 0) };
        button.FlatAppearance.BorderColor = line;
        button.FlatAppearance.MouseOverBackColor = Color.FromArgb(52, 52, 56);
        MakeRounded(button, 18);
        button.Click += click;
        return button;
    }

    internal static void MakeRounded(Control control, int radius)
    {
        void Apply(object? _, EventArgs __)
        {
            if (control.Width < 2 || control.Height < 2) return;
            using var path = RoundedPath(new Rectangle(0, 0, control.Width, control.Height), radius);
            control.Region = new Region(path);
        }
        control.Resize += Apply;
        Apply(null, EventArgs.Empty);
    }

    private static System.Drawing.Drawing2D.GraphicsPath RoundedPath(Rectangle rect, int radius)
    {
        var path = new System.Drawing.Drawing2D.GraphicsPath();
        var d = radius * 2;
        path.AddArc(rect.Left, rect.Top, d, d, 180, 90);
        path.AddArc(rect.Right - d, rect.Top, d, d, 270, 90);
        path.AddArc(rect.Right - d, rect.Bottom - d, d, d, 0, 90);
        path.AddArc(rect.Left, rect.Bottom - d, d, d, 90, 90);
        path.CloseFigure();
        return path;
    }

    private void StyleTabs(TabControl tabs)
    {
        tabs.DrawMode = TabDrawMode.OwnerDrawFixed;
        tabs.ItemSize = new Size(132, 42);
        tabs.SizeMode = TabSizeMode.Fixed;
        tabs.DrawItem += (_, e) =>
        {
            var selected = e.Index == tabs.SelectedIndex;
            var bounds = e.Bounds;
            e.Graphics.SmoothingMode = System.Drawing.Drawing2D.SmoothingMode.AntiAlias;
            var pill = Rectangle.Inflate(bounds, -3, -3);
            using var path = RoundedPath(pill, 12);
            using var brush = new SolidBrush(selected ? text : panelRaised);
            e.Graphics.FillPath(brush, path);
            if (!selected)
            {
                using var border = new Pen(line);
                e.Graphics.DrawPath(border, path);
            }
            TextRenderer.DrawText(e.Graphics, tabs.TabPages[e.Index].Text, new Font("Segoe UI", 9, selected ? FontStyle.Bold : FontStyle.Regular),
                Rectangle.Inflate(pill, -10, -1), selected ? ink : muted,
                TextFormatFlags.HorizontalCenter | TextFormatFlags.VerticalCenter | TextFormatFlags.NoPadding | TextFormatFlags.EndEllipsis);
        };
    }

    private void SetupCards(FlowLayoutPanel cards)
    {
        cards.Dock = DockStyle.Fill;
        cards.AutoScroll = true;
        cards.WrapContents = true;
        // Keep the final row clear of the app's bottom status bar when scrolling.
        cards.Padding = new Padding(18, 16, 18, 56);
        cards.BackColor = ink;
        typeof(Control).GetProperty("DoubleBuffered", System.Reflection.BindingFlags.Instance | System.Reflection.BindingFlags.NonPublic)
            ?.SetValue(cards, true);
    }

    private void RefreshViews()
    {
        PopulateFilamentCards(filamentCards);
        PopulateNozzleCards(nozzleCards);
        PopulateOverviewList();
        PopulateShoppingCards();
        UpdateStatus();
    }

    private void PopulateFilamentCards(FlowLayoutPanel cards)
    {
        var items = SortSpools(data.Spools.Where(MatchesSpoolView).Where(MatchesSpoolSearch));
        var rows = new List<Control> { SectionHeading("FILAMENT") };
        if (items.Count == 0) rows.Add(OverviewEmptyRow(EmptyInventoryMessage("filament")));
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
        var items = SortNozzles(data.Nozzles.Where(MatchesNozzleView).Where(MatchesNozzleSearch));
        var rows = new List<Control> { SectionHeading("NOZZLES") };
        if (items.Count == 0) rows.Add(OverviewEmptyRow(EmptyInventoryMessage("nozzle")));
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
        var rows = new List<Control> { SectionHeading("FILAMENT") };
        var spools = SortSpools(data.Spools.Where(MatchesSpoolView).Where(MatchesSpoolSearch));
        if (spools.Count == 0) rows.Add(OverviewEmptyRow(EmptyInventoryMessage("filament")));
        foreach (var spool in spools)
            rows.Add(MakeOverviewRow("FILAMENT",
                $"{spool.Brand}  ·  {spool.Type}  ·  {spool.Color}",
                SpoolDetails(spool),
                spool.Quantity, quantity => UpdateSpoolQuantity(spool, quantity),
                () => EditSpool(spool), () => DeleteSpool(spool), $"spool:{spool.Id}",
                "Use…", () => UseFilament(spool), "Finish spool", () => FinishSpool(spool), SpoolProgress(spool)));

        rows.Add(SectionHeading("NOZZLES"));
        var nozzles = SortNozzles(data.Nozzles.Where(MatchesNozzleView).Where(MatchesNozzleSearch));
        if (nozzles.Count == 0) rows.Add(OverviewEmptyRow(EmptyInventoryMessage("nozzle")));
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
        var shoppingItems = SortShopping(data.ShoppingList.Where(MatchesShoppingSearch));
        var rows = new List<Control> { SectionHeading("SHOPPING LIST") };
        if (shoppingItems.Count == 0)
            rows.Add(OverviewEmptyRow(string.IsNullOrWhiteSpace(searchBox.Text) ? "Your shopping list is empty" : "No shopping-list items match your search"));
        foreach (var item in shoppingItems)
        {
            var price = item.Category.Equals("Filament", StringComparison.OrdinalIgnoreCase) ? item.PricePerSpool : item.PricePerUnit;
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

    private static bool SameText(string? left, string? right) =>
        string.Equals((left ?? "").Trim(), (right ?? "").Trim(), StringComparison.OrdinalIgnoreCase);

    private bool MatchesSearch(params string?[] values)
    {
        var query = searchBox.Text.Trim();
        if (query.Length == 0) return true;
        var terms = query.Split(new[] { ' ' }, StringSplitOptions.RemoveEmptyEntries);
        return terms.All(term => values.Any(value => value is not null && value.IndexOf(term, StringComparison.OrdinalIgnoreCase) >= 0));
    }

    private bool MatchesSpoolSearch(Spool spool) =>
        MatchesSearch(spool.Brand, spool.Type, spool.Color, spool.Diameter, spool.Notes);

    private bool MatchesNozzleSearch(NozzleStock nozzle) =>
        MatchesSearch(nozzle.PrinterBrand, nozzle.System, nozzle.Diameter, nozzle.Material, nozzle.Notes);

    private bool MatchesShoppingSearch(ShoppingItem item) =>
        MatchesSearch(item.Name, item.Category, item.Brand, item.Type, item.Color, item.Diameter, item.Material, item.Notes);

    private bool MatchesSpoolView(Spool spool) => viewCombo.SelectedIndex switch
    {
        1 => spool.Quantity <= 0,
        2 => true,
        _ => spool.Quantity > 0
    };

    private bool MatchesNozzleView(NozzleStock nozzle) => viewCombo.SelectedIndex switch
    {
        1 => nozzle.Quantity <= 0,
        2 => true,
        _ => nozzle.Quantity > 0
    };

    private List<Spool> SortSpools(IEnumerable<Spool> source) => sortCombo.SelectedIndex switch
    {
        1 => source.OrderBy(s => s.Type).ThenBy(s => s.Brand).ThenBy(s => s.Color).ToList(),
        2 => source.OrderByDescending(s => s.Quantity).ThenBy(s => s.Brand).ThenBy(s => s.Type).ToList(),
        3 => source.OrderBy(s => s.Quantity).ThenBy(s => s.Brand).ThenBy(s => s.Type).ToList(),
        4 => source.OrderByDescending(s => s.AddedAt ?? "", StringComparer.Ordinal).ThenBy(s => s.Brand).ThenBy(s => s.Type).ToList(),
        _ => source.OrderBy(s => s.Brand).ThenBy(s => s.Type).ThenBy(s => s.Color).ToList()
    };

    private List<NozzleStock> SortNozzles(IEnumerable<NozzleStock> source) => sortCombo.SelectedIndex switch
    {
        1 => source.OrderBy(n => n.System).ThenBy(n => n.PrinterBrand).ThenBy(n => n.Diameter).ToList(),
        2 => source.OrderByDescending(n => n.Quantity).ThenBy(n => n.PrinterBrand).ThenBy(n => n.System).ToList(),
        3 => source.OrderBy(n => n.Quantity).ThenBy(n => n.PrinterBrand).ThenBy(n => n.System).ToList(),
        4 => source.OrderByDescending(n => n.AddedAt ?? "", StringComparer.Ordinal).ThenBy(n => n.PrinterBrand).ThenBy(n => n.System).ToList(),
        _ => source.OrderBy(n => n.PrinterBrand).ThenBy(n => n.System).ThenBy(n => n.Diameter).ToList()
    };

    private List<ShoppingItem> SortShopping(IEnumerable<ShoppingItem> source) => sortCombo.SelectedIndex switch
    {
        1 => source.OrderBy(s => s.Category).ThenBy(s => s.Type).ThenBy(s => s.Name).ToList(),
        2 => source.OrderByDescending(s => s.Quantity).ThenBy(s => s.Name).ToList(),
        3 => source.OrderBy(s => s.Quantity).ThenBy(s => s.Name).ToList(),
        4 => source.OrderByDescending(s => s.AddedAt ?? "", StringComparer.Ordinal).ThenBy(s => s.Name).ToList(),
        _ => source.OrderBy(s => s.Name).ToList()
    };

    private string EmptyInventoryMessage(string noun)
    {
        if (!string.IsNullOrWhiteSpace(searchBox.Text)) return $"No {noun} matches your search";
        if (viewCombo.SelectedIndex == 1) return $"No empty or used-up {noun}";
        return $"No {noun} in inventory";
    }

    private static int ActiveSpoolRemaining(Spool spool) =>
        spool.SpoolRemainings.Count > 0 ? spool.SpoolRemainings[0] : 0;

    private static bool IsLowStock(Spool spool)
    {
        if (spool.Quantity <= 0) return false;
        if (spool.Quantity <= 1) return true;
        var totalRemaining = spool.SpoolRemainings.Sum(r => (long)Math.Max(0, r));
        return spool.SpoolWeightGrams > 0 && totalRemaining <= spool.SpoolWeightGrams * LowStockRemainingRatio;
    }

    private static bool IsLowStock(NozzleStock nozzle) => nozzle.Quantity > 0 && nozzle.Quantity <= 1;

    private static double SpoolProgress(Spool spool) =>
        spool.SpoolWeightGrams <= 0 ? 0 : Math.Max(0, Math.Min(1, (double)ActiveSpoolRemaining(spool) / spool.SpoolWeightGrams));

    private static string SpoolDetails(Spool spool)
    {
        var active = ActiveSpoolRemaining(spool);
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
        if (spool.PricePerSpool > 0) details += $"  ·  {spool.PricePerSpool:0.00} each";
        if (IsLowStock(spool)) details = "LOW STOCK  ·  " + details;
        return details;
    }

    private static string NozzleDetails(NozzleStock nozzle)
    {
        var details = $"{nozzle.Diameter}  ·  {nozzle.Material}";
        if (nozzle.PricePerUnit > 0) details += $"  ·  {nozzle.PricePerUnit:0.00} each";
        if (IsLowStock(nozzle)) details = "LOW STOCK  ·  " + details;
        return details;
    }

    private static void ReplaceListRows(FlowLayoutPanel list, List<Control> rows)
    {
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
    }

    private Label SectionHeading(string label) =>
        new() { Text = label, ForeColor = muted, BackColor = ink, Font = fontSection, TextAlign = ContentAlignment.MiddleLeft, AutoSize = false, Size = new Size(Math.Max(700, overviewList.ClientSize.Width - 40), 34), Margin = new Padding(4, 8, 4, 2) };

    private Control OverviewEmptyRow(string message) =>
        new Label { Text = message, ForeColor = muted, BackColor = ink, Font = fontEmpty, TextAlign = ContentAlignment.MiddleLeft, AutoSize = false, Size = new Size(Math.Max(700, overviewList.ClientSize.Width - 40), 38), Margin = new Padding(8, 0, 4, 0) };

    private Control MakeOverviewRow(string category, string title, string details, int quantity, Action<int> changeQuantity, Action edit, Action delete, string rowKey, string? extraText = null, Action? extraAction = null, string? extraText2 = null, Action? extraAction2 = null, double? progressFraction = null)
    {
        var row = new Panel
        {
            Width = Math.Max(700, ClientSize.Width - 90),
            Height = 68,
            BackColor = ink,
            Margin = new Padding(4, 0, 4, 0)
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
            Location = new Point(row.Width - 218 - shift, 19),
            Size = new Size(64, 30),
            Tag = rowKey,
            DropDownStyle = ComboBoxStyle.DropDownList,
            BackColor = panelRaised,
            ForeColor = text,
            Font = fontRowQuantity,
            Anchor = AnchorStyles.Top | AnchorStyles.Right,
            IntegralHeight = true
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
            Text = "Edit",
            Size = new Size(54, 30),
            Location = new Point(row.Width - 140, 19),
            BackColor = panelRaised,
            ForeColor = text,
            FlatStyle = FlatStyle.Flat,
            Font = fontRowButton,
            Cursor = Cursors.Hand,
            Anchor = AnchorStyles.Top | AnchorStyles.Right
        };
        editButton.FlatAppearance.BorderColor = line;
        editButton.Click += (_, _) => edit();
        var deleteButton = new Button
        {
            Text = "Delete",
            Size = new Size(64, 30),
            Location = new Point(row.Width - 76, 19),
            BackColor = panelRaised,
            ForeColor = Color.FromArgb(235, 146, 146),
            FlatStyle = FlatStyle.Flat,
            Font = fontRowButton,
            Cursor = Cursors.Hand,
            Anchor = AnchorStyles.Top | AnchorStyles.Right
        };
        deleteButton.FlatAppearance.BorderColor = line;
        deleteButton.Click += (_, _) => delete();

        Button? extraButton = null;
        if (extraAction is not null)
        {
            extraButton = new Button
            {
                Text = extraText ?? "",
                Size = new Size(80, 30),
                Location = new Point(row.Width - 232, 19),
                BackColor = panelRaised,
                ForeColor = text,
                FlatStyle = FlatStyle.Flat,
                Font = fontRowButton,
                Cursor = Cursors.Hand,
                Anchor = AnchorStyles.Top | AnchorStyles.Right
            };
            extraButton.FlatAppearance.BorderColor = line;
            extraButton.Click += (_, _) => extraAction();
        }
        Button? extraButton2 = null;
        if (extraAction2 is not null)
        {
            extraButton2 = new Button
            {
                Text = extraText2 ?? "",
                Size = new Size(92, 30),
                Location = new Point(row.Width - 330, 19),
                BackColor = panelRaised,
                ForeColor = text,
                FlatStyle = FlatStyle.Flat,
                Font = fontRowButton,
                Cursor = Cursors.Hand,
                Anchor = AnchorStyles.Top | AnchorStyles.Right
            };
            extraButton2.FlatAppearance.BorderColor = line;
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
                var color = ratio <= LowStockRemainingRatio
                    ? Color.FromArgb(235, 146, 146)
                    : ratio <= 0.5 ? Color.FromArgb(235, 190, 120) : green;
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
                var shift = row.Tag is int value ? value : 0;
                foreach (Control child in row.Controls)
                {
                    if (child is Label label && (label.Location.Y == 3 || label.Location.Y == 29))
                        label.Width = Math.Max(140, row.Width - 390 - shift);
                    else if (child is Panel bar && Equals(bar.Tag, "progress"))
                        bar.Width = Math.Min(220, Math.Max(80, row.Width - 390 - shift));
                }
            }
        }
    }

    private Control EmptyState(string heading, string detail)
    {
        var box = new Panel { Width = 560, Height = 190, BackColor = panel, Margin = new Padding(4, 8, 12, 12), Padding = new Padding(24) };
        MakeRounded(box, 14);
        var icon = new Label { Text = "＋", ForeColor = green, Font = new Font("Segoe UI", 26, FontStyle.Regular), AutoSize = true, Location = new Point(24, 18) };
        var title = new Label { Text = heading, ForeColor = text, Font = new Font("Segoe UI Semibold", 14, FontStyle.Bold), AutoSize = true, Location = new Point(28, 76) };
        var body = new Label { Text = detail, ForeColor = muted, Font = new Font("Segoe UI", 9), AutoSize = true, Location = new Point(28, 108) };
        box.Controls.AddRange([icon, title, body]);
        return box;
    }

    private Control MakeStockCard(string eyebrow, string heading, string detail, string description, int quantity, string note, Action edit, Action delete)
    {
        var card = new Panel { Width = 420, Height = 166, BackColor = panel, Margin = new Padding(4, 4, 14, 14), Padding = new Padding(16) };
        MakeRounded(card, 14);
        var accent = new Panel { Dock = DockStyle.Left, Width = 3, BackColor = green };
        var brand = new Label { Text = eyebrow.ToUpperInvariant(), ForeColor = green, Font = new Font("Segoe UI", 8, FontStyle.Bold), AutoSize = true, Location = new Point(18, 13) };
        var name = new Label { Text = heading, ForeColor = text, Font = new Font("Segoe UI", 11, FontStyle.Bold), AutoSize = false, TextAlign = ContentAlignment.MiddleLeft, Size = new Size(335, 26), Location = new Point(18, 38), UseCompatibleTextRendering = true, AutoEllipsis = true };
        var type = new Label { Text = detail, ForeColor = muted, Font = new Font("Segoe UI", 9), AutoSize = false, TextAlign = ContentAlignment.MiddleLeft, Size = new Size(345, 22), Location = new Point(19, 67), UseCompatibleTextRendering = true };
        var foot = new Label { Text = description + (string.IsNullOrWhiteSpace(note) ? "" : Environment.NewLine + note), ForeColor = muted, Font = new Font("Segoe UI", 8), AutoSize = false, Size = new Size(245, 40), Location = new Point(19, 101), AutoEllipsis = false, UseCompatibleTextRendering = true };
        var badge = new Label { Text = quantity.ToString(), ForeColor = ink, BackColor = green, Font = new Font("Segoe UI", 11, FontStyle.Bold), TextAlign = ContentAlignment.MiddleCenter, Size = new Size(42, 26), Location = new Point(357, 7) };
        var editButton = new Button { Text = "Edit", Size = new Size(58, 30), Location = new Point(270, 118), BackColor = panelRaised, ForeColor = text, FlatStyle = FlatStyle.Flat, Font = new Font("Segoe UI", 8, FontStyle.Bold), Cursor = Cursors.Hand };
        editButton.FlatAppearance.BorderColor = line;
        MakeRounded(editButton, 13);
        editButton.Click += (_, _) => edit();
        var deleteButton = new Button { Text = "Delete", Size = new Size(70, 30), Location = new Point(335, 118), BackColor = panelRaised, ForeColor = Color.FromArgb(235, 146, 146), FlatStyle = FlatStyle.Flat, Font = new Font("Segoe UI", 8, FontStyle.Bold), Cursor = Cursors.Hand };
        deleteButton.FlatAppearance.BorderColor = line;
        MakeRounded(deleteButton, 13);
        deleteButton.Click += (_, _) => delete();
        card.Controls.AddRange([accent, brand, name, type, foot, badge, editButton, deleteButton]);
        return card;
    }

    private void AddSpool(Spool? existing = null)
    {
        var selectedBrand = existing?.Brand ?? "Other";
        var typeOptions = ReferenceCatalog.TypesForBrand(selectedBrand).ToList();
        var colorOptions = ReferenceCatalog.ColorsForBrand(selectedBrand).ToList();
        if (existing is not null && !typeOptions.Contains(existing.Type, StringComparer.OrdinalIgnoreCase)) typeOptions.Add(existing.Type);
        if (existing is not null && !colorOptions.Contains(existing.Color, StringComparer.OrdinalIgnoreCase)) colorOptions.Add(existing.Color);
        using var form = new EntryForm(existing is null ? "Add filament to inventory" : "Edit filament");
        var brand = form.AddCombo("Brand", ReferenceCatalog.FilamentBrands, selectedBrand);
        var type = form.AddCombo("Filament type", typeOptions, existing?.Type ?? ReferenceCatalog.DefaultTypeForBrand(selectedBrand));
        var color = form.AddCombo("Color", colorOptions, existing?.Color ?? "Black");
        brand.TextChanged += (_, _) =>
        {
            // Avoid rebuilding the type and color lists on every keystroke.
            if (!ReferenceCatalog.FilamentBrands.Contains(brand.Text, StringComparer.OrdinalIgnoreCase) &&
                !string.Equals(brand.Text, "Other", StringComparison.OrdinalIgnoreCase)) return;
            var availableTypes = ReferenceCatalog.TypesForBrand(brand.Text);
            var keepType = availableTypes.Contains(type.Text, StringComparer.OrdinalIgnoreCase) ? type.Text : ReferenceCatalog.DefaultTypeForBrand(brand.Text);
            type.BeginUpdate();
            type.Items.Clear();
            type.Items.AddRange(availableTypes.Cast<object>().ToArray());
            type.Text = keepType;
            type.EndUpdate();

            var availableColors = ReferenceCatalog.ColorsForBrand(brand.Text);
            var keepColor = availableColors.Contains(color.Text, StringComparer.OrdinalIgnoreCase) ? color.Text : availableColors[0];
            color.BeginUpdate();
            color.Items.Clear();
            color.Items.AddRange(availableColors.Cast<object>().ToArray());
            color.Text = keepColor;
            color.EndUpdate();
        };
        form.AddCombo("Filament diameter", ["1.75 mm", "2.85 mm", "3.00 mm"], existing?.Diameter ?? "1.75 mm");
        form.AddNumber("Spool weight (grams)", existing?.SpoolWeightGrams ?? 1000, 1, 100000);
        form.AddNumber("Spool count", existing?.Quantity ?? 1, 0, 100000);
        form.AddNumber("Remaining grams per spool", existing is null ? 1000 : ActiveSpoolRemaining(existing), 0, 100000);
        form.AddMoney("Price per spool", existing?.PricePerSpool ?? 0m, 0m, 1000000m);
        form.AddText("Notes", existing?.Notes ?? "");
        if (form.ShowDialog(this) != DialogResult.OK) return;
        var updated = new Spool
        {
            Id = existing?.Id ?? Guid.NewGuid(),
            Brand = form.Value("Brand"),
            Type = form.Value("Filament type"),
            Color = form.Value("Color"),
            Diameter = form.Value("Filament diameter"),
            PricePerSpool = form.Money("Price per spool"),
            Notes = form.Value("Notes"),
            AddedAt = existing is null ? DateTime.UtcNow.ToString("O") : (existing.AddedAt ?? ""),
            SpoolRemainings = existing?.SpoolRemainings?.ToList() ?? new List<int>()
        };
        SpoolInventory.ApplyEdit(updated,
            form.Number("Spool count"),
            form.Number("Remaining grams per spool"),
            form.Number("Spool weight (grams)"));
        if (existing is null)
        {
            var duplicate = data.Spools.FirstOrDefault(s =>
                SameText(s.Brand, updated.Brand) &&
                SameText(s.Type, updated.Type) &&
                SameText(s.Color, updated.Color) &&
                SameText(s.Diameter, updated.Diameter) &&
                s.SpoolWeightGrams == updated.SpoolWeightGrams);
            if (duplicate is not null)
            {
                var choice = MessageBox.Show(this,
                    $"A matching filament already exists:\n\n{duplicate.Brand} {duplicate.Type} · {duplicate.Color} · {duplicate.Diameter} · {duplicate.SpoolWeightGrams:N0} g\nQuantity in stock: {duplicate.Quantity}\n\n" +
                    "Yes = Merge into existing (add spools)\nNo = Add as a separate entry\nCancel = Go back",
                    "Possible duplicate", MessageBoxButtons.YesNoCancel, MessageBoxIcon.Question, MessageBoxDefaultButton.Button1);
                if (choice == DialogResult.Cancel) return;
                if (choice == DialogResult.Yes)
                {
                    SpoolInventory.Normalize(duplicate);
                    duplicate.SpoolRemainings.AddRange(updated.SpoolRemainings);
                    SpoolInventory.Sync(duplicate);
                    if (duplicate.PricePerSpool <= 0m && updated.PricePerSpool > 0m)
                        duplicate.PricePerSpool = updated.PricePerSpool;
                }
                else data.Spools.Add(updated);
            }
            else data.Spools.Add(updated);
        }
        else data.Spools[data.Spools.FindIndex(s => s.Id == existing.Id)] = updated;
        SaveAndRefreshFilament();
    }

    private void EditSpool(Spool spool) => AddSpool(spool);

    private void DeleteSpool(Spool spool)
    {
        if (MessageBox.Show(this, $"Delete {spool.Brand} {spool.Type} · {spool.Color} from inventory?", "Delete filament",
                MessageBoxButtons.YesNo, MessageBoxIcon.Warning) != DialogResult.Yes) return;
        PushUndo("delete filament");
        data.Spools.RemoveAll(s => s.Id == spool.Id);
        SaveAndRefreshFilament();
    }

    private void UpdateSpoolQuantity(Spool spool, int quantity)
    {
        var stored = data.Spools.FirstOrDefault(s => s.Id == spool.Id);
        if (stored is null) return;
        var previousQuantity = stored.Quantity;
        var previousRemaining = stored.RemainingGrams;
        var previousList = stored.SpoolRemainings.ToList();
        SpoolInventory.SetQuantity(stored, quantity);
        if (!SaveDataOnly())
        {
            stored.Quantity = previousQuantity;
            stored.RemainingGrams = previousRemaining;
            stored.SpoolRemainings = previousList;
            SyncQuantityDropdowns($"spool:{spool.Id}", previousQuantity);
            return;
        }
        SyncQuantityDropdowns($"spool:{spool.Id}", stored.Quantity);
        if (quantity == 0 || previousQuantity == 0 || viewCombo.SelectedIndex == 1 || sortCombo.SelectedIndex is 2 or 3)
            RefreshFilamentViews();
    }

    private void AddNozzle(NozzleStock? existing = null)
    {
        using var form = new EntryForm(existing is null ? "Add nozzle inventory" : "Edit nozzle");
        form.AddCombo("Printer brand", ["Bambu Lab", "Creality", "Prusa", "Anycubic", "Elegoo", "Flashforge", "QIDI", "Raise3D", "Voron / custom", "Other"], existing?.PrinterBrand ?? "Bambu Lab");
        form.AddCombo("Nozzle system", ReferenceCatalog.NozzleSystems, existing?.System ?? "MK8");
        form.AddCombo("Diameter", ReferenceCatalog.NozzleDiameters, existing?.Diameter ?? "0.4 mm");
        form.AddCombo("Material", ReferenceCatalog.NozzleMaterials, existing?.Material ?? "Brass");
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
            var duplicate = data.Nozzles.FirstOrDefault(n =>
                SameText(n.PrinterBrand, updated.PrinterBrand) &&
                SameText(n.System, updated.System) &&
                SameText(n.Diameter, updated.Diameter) &&
                SameText(n.Material, updated.Material));
            if (duplicate is not null)
            {
                var choice = MessageBox.Show(this,
                    $"A matching nozzle already exists:\n\n{duplicate.PrinterBrand} {duplicate.System} · {duplicate.Diameter} · {duplicate.Material}\nQuantity in stock: {duplicate.Quantity}\n\n" +
                    "Yes = Merge into existing (add quantity)\nNo = Add as a separate entry\nCancel = Go back",
                    "Possible duplicate", MessageBoxButtons.YesNoCancel, MessageBoxIcon.Question, MessageBoxDefaultButton.Button1);
                if (choice == DialogResult.Cancel) return;
                if (choice == DialogResult.Yes)
                {
                    duplicate.Quantity += updated.Quantity;
                    if (duplicate.PricePerUnit <= 0m && updated.PricePerUnit > 0m)
                        duplicate.PricePerUnit = updated.PricePerUnit;
                }
                else data.Nozzles.Add(updated);
            }
            else data.Nozzles.Add(updated);
        }
        else data.Nozzles[data.Nozzles.FindIndex(n => n.Id == existing.Id)] = updated;
        SaveAndRefreshNozzles();
    }

    private void EditNozzle(NozzleStock nozzle) => AddNozzle(nozzle);

    private void DeleteNozzle(NozzleStock nozzle)
    {
        if (MessageBox.Show(this, $"Delete {nozzle.PrinterBrand} {nozzle.System} {nozzle.Diameter} from inventory?", "Delete nozzle",
                MessageBoxButtons.YesNo, MessageBoxIcon.Warning) != DialogResult.Yes) return;
        PushUndo("delete nozzle");
        data.Nozzles.RemoveAll(n => n.Id == nozzle.Id);
        SaveAndRefreshNozzles();
    }

    private void UpdateNozzleQuantity(NozzleStock nozzle, int quantity)
    {
        var stored = data.Nozzles.FirstOrDefault(n => n.Id == nozzle.Id);
        if (stored is null) return;
        stored.Quantity = quantity;
        if (!SaveDataOnly()) return;
        SyncQuantityDropdowns($"nozzle:{nozzle.Id}", quantity);
        if (quantity == 0 || viewCombo.SelectedIndex == 1 || sortCombo.SelectedIndex is 2 or 3)
            RefreshNozzleViews();
    }

    private void AddShoppingItem(ShoppingItem? existing = null)
    {
        using var form = new EntryForm(existing is null ? "Add shopping-list item" : "Edit shopping-list item");
        var category = form.AddCombo("Item type", ["Filament", "Nozzle"], existing?.Category ?? "Filament");

        var brand = form.AddCombo("Filament brand", ReferenceCatalog.FilamentBrands, existing?.Category == "Filament" ? existing.Brand : "Bambu Lab");
        var filamentTypes = ReferenceCatalog.TypesForBrand(existing?.Category == "Filament" ? existing.Brand : "Bambu Lab").ToList();
        if (existing is not null && !string.IsNullOrWhiteSpace(existing.Type) && !filamentTypes.Contains(existing.Type, StringComparer.OrdinalIgnoreCase)) filamentTypes.Add(existing.Type);
        var filamentType = form.AddCombo("Filament type", filamentTypes, existing?.Category == "Filament" ? existing.Type : "PLA Basic");
        var colors = ReferenceCatalog.ColorsForBrand(existing?.Category == "Filament" ? existing.Brand : "Bambu Lab").ToList();
        if (existing is not null && !string.IsNullOrWhiteSpace(existing.Color) && !colors.Contains(existing.Color, StringComparer.OrdinalIgnoreCase)) colors.Add(existing.Color);
        var color = form.AddCombo("Filament color", colors, existing?.Category == "Filament" ? existing.Color : "Black");
        form.AddCombo("Filament diameter", ["1.75 mm", "2.85 mm", "3.00 mm"], existing?.Category == "Filament" ? existing.Diameter : "1.75 mm");
        form.AddNumber("Spool weight (grams)", existing?.Category == "Filament" ? existing.SpoolWeightGrams : 1000, 1, 100000);
        form.AddMoney("Price per spool", existing?.Category == "Filament" ? existing.PricePerSpool : 0m, 0m, 1000000m);

        form.AddCombo("Printer brand", ["Bambu Lab", "Creality", "Prusa", "Anycubic", "Elegoo", "Flashforge", "QIDI", "Raise3D", "Voron / custom", "Other"], existing?.Category == "Nozzle" ? existing.Brand : "Bambu Lab");
        form.AddCombo("Nozzle system", ReferenceCatalog.NozzleSystems, existing?.Category == "Nozzle" ? existing.Type : "Bambu Lab A1");
        form.AddCombo("Nozzle diameter", ReferenceCatalog.NozzleDiameters, existing?.Category == "Nozzle" ? existing.Diameter : "0.4 mm");
        form.AddCombo("Nozzle material", ReferenceCatalog.NozzleMaterials, existing?.Category == "Nozzle" ? existing.Material : "Brass");
        form.AddMoney("Price per nozzle", existing?.Category == "Nozzle" ? existing.PricePerUnit : 0m, 0m, 1000000m);

        form.AddNumber("Quantity needed", existing?.Quantity ?? 1, 1, 100000);
        form.AddText("Notes", existing?.Notes ?? "");

        var filamentFields = new[] { "Filament brand", "Filament type", "Filament color", "Filament diameter", "Spool weight (grams)", "Price per spool" };
        var nozzleFields = new[] { "Printer brand", "Nozzle system", "Nozzle diameter", "Nozzle material", "Price per nozzle" };
        void SetShoppingFields()
        {
            var isFilament = category.Text.Equals("Filament", StringComparison.OrdinalIgnoreCase);
            foreach (var field in filamentFields) form.SetFieldVisible(field, isFilament);
            foreach (var field in nozzleFields) form.SetFieldVisible(field, !isFilament);
        }
        category.TextChanged += (_, _) => SetShoppingFields();
        SetShoppingFields();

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
            filamentType.EndUpdate();

            var availableColors = ReferenceCatalog.ColorsForBrand(brand.Text);
            var keepColor = availableColors.Contains(color.Text, StringComparer.OrdinalIgnoreCase) ? color.Text : availableColors[0];
            color.BeginUpdate();
            color.Items.Clear();
            color.Items.AddRange(availableColors.Cast<object>().ToArray());
            color.Text = keepColor;
            color.EndUpdate();
        };
        if (form.ShowDialog(this) != DialogResult.OK) return;
        var isFilament = category.Text.Equals("Filament", StringComparison.OrdinalIgnoreCase);
        var itemBrand = form.Value(isFilament ? "Filament brand" : "Printer brand");
        var itemType = form.Value(isFilament ? "Filament type" : "Nozzle system");
        var itemColor = isFilament ? form.Value("Filament color") : "";
        var diameter = form.Value(isFilament ? "Filament diameter" : "Nozzle diameter");
        var material = isFilament ? "" : form.Value("Nozzle material");
        var updated = new ShoppingItem
        {
            Id = existing?.Id ?? Guid.NewGuid(),
            Category = isFilament ? "Filament" : "Nozzle",
            Brand = itemBrand,
            Type = itemType,
            Color = itemColor,
            Diameter = diameter,
            Material = material,
            SpoolWeightGrams = isFilament ? form.Number("Spool weight (grams)") : 0,
            Name = isFilament
                ? $"{itemBrand} {itemType} · {itemColor}"
                : $"{itemBrand} {itemType} · {diameter} {material}",
            Quantity = form.Number("Quantity needed"),
            PricePerSpool = isFilament ? form.Money("Price per spool") : 0m,
            PricePerUnit = isFilament ? 0m : form.Money("Price per nozzle"),
            Unit = isFilament ? "spools" : "pcs",
            Notes = form.Value("Notes"),
            AddedAt = existing is null ? DateTime.UtcNow.ToString("O") : (existing.AddedAt ?? "")
        };
        if (existing is null) data.ShoppingList.Add(updated);
        else data.ShoppingList[data.ShoppingList.FindIndex(s => s.Id == existing.Id)] = updated;
        SaveAndRefreshShopping();
    }

    private void EditShoppingItem(ShoppingItem item) => AddShoppingItem(item);

    private void DeleteShoppingItem(ShoppingItem item)
    {
        if (MessageBox.Show(this, $"Remove “{item.Name}” from the shopping list?", "Delete shopping item",
                MessageBoxButtons.YesNo, MessageBoxIcon.Warning) != DialogResult.Yes) return;
        PushUndo("remove shopping item");
        data.ShoppingList.RemoveAll(s => s.Id == item.Id);
        SaveAndRefreshShopping();
    }

    private void ClearShoppingList()
    {
        if (data.ShoppingList.Count == 0) return;
        if (MessageBox.Show(this, "Clear all items from the shopping list?\n\nYou can undo this with the Undo button or Ctrl+Z.", "Clear shopping list",
                MessageBoxButtons.YesNo, MessageBoxIcon.Warning) != DialogResult.Yes) return;
        PushUndo("clear shopping list");
        data.ShoppingList.Clear();
        SaveAndRefreshShopping();
    }

    private void UpdateShoppingQuantity(ShoppingItem item, int quantity)
    {
        var stored = data.ShoppingList.FirstOrDefault(s => s.Id == item.Id);
        if (stored is null) return;
        stored.Quantity = quantity;
        if (!SaveDataOnly()) return;
        SyncQuantityDropdowns($"shopping:{item.Id}", quantity);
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
        PushUndo("use filament");
        var previous = stored.SpoolRemainings.ToList();
        SpoolInventory.Consume(stored, spoolIndex, used);
        if (!SaveDataOnly())
        {
            stored.SpoolRemainings = previous;
            SpoolInventory.Sync(stored);
            undoStack.RemoveAt(undoStack.Count - 1);
            UpdateUndoButton();
            return;
        }
        RefreshFilamentViews();
    }

    private void FinishSpool(Spool spool)
    {
        var stored = data.Spools.FirstOrDefault(s => s.Id == spool.Id);
        if (stored is null) return;
        SpoolInventory.Normalize(stored);
        if (stored.SpoolRemainings.Count == 0)
        {
            MessageBox.Show(this, "There is no open spool to finish for this filament.", "Finish spool",
                MessageBoxButtons.OK, MessageBoxIcon.Information);
            return;
        }
        var open = stored.SpoolRemainings[0];
        var remainingCount = stored.SpoolRemainings.Count - 1;
        var detail = remainingCount == 0
            ? "This removes the last spool from inventory."
            : $"{remainingCount} other spool(s) will remain in inventory.";
        if (MessageBox.Show(this, $"Finish the open spool ({open:N0} g remaining)?\n\n{detail}\n\nYou can undo this with the Undo button or Ctrl+Z.",
                "Finish spool", MessageBoxButtons.YesNo, MessageBoxIcon.Warning) != DialogResult.Yes) return;

        PushUndo("finish spool");
        var previous = stored.SpoolRemainings.ToList();
        SpoolInventory.FinishOpen(stored);
        if (!SaveDataOnly())
        {
            stored.SpoolRemainings = previous;
            SpoolInventory.Sync(stored);
            undoStack.RemoveAt(undoStack.Count - 1);
            UpdateUndoButton();
            return;
        }
        RefreshFilamentViews();
    }

    private void MarkShoppingPurchased(ShoppingItem item)
    {
        var stored = data.ShoppingList.FirstOrDefault(s => s.Id == item.Id);
        if (stored is null) return;
        if (MessageBox.Show(this, $"Move “{stored.Name}” ({stored.Quantity} {stored.Unit}) into inventory?", "Mark as purchased",
                MessageBoxButtons.YesNo, MessageBoxIcon.Question) != DialogResult.Yes) return;

        PushUndo("mark item purchased");
        Spool? addedSpool = null;
        NozzleStock? addedNozzle = null;
        if (stored.Category.Equals("Filament", StringComparison.OrdinalIgnoreCase))
        {
            var brand = string.IsNullOrWhiteSpace(stored.Brand) ? "Other" : stored.Brand.Trim();
            var weight = stored.SpoolWeightGrams > 0 ? stored.SpoolWeightGrams : 1000;
            var quantity = Math.Max(1, stored.Quantity);
            addedSpool = new Spool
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
                AddedAt = DateTime.UtcNow.ToString("O")
            };
            data.Spools.Add(addedSpool);
        }
        else
        {
            addedNozzle = new NozzleStock
            {
                PrinterBrand = string.IsNullOrWhiteSpace(stored.Brand) ? "Other" : stored.Brand.Trim(),
                System = string.IsNullOrWhiteSpace(stored.Type) ? "Other / custom" : stored.Type.Trim(),
                Diameter = string.IsNullOrWhiteSpace(stored.Diameter) ? "0.4 mm" : stored.Diameter.Trim(),
                Material = string.IsNullOrWhiteSpace(stored.Material) ? "Brass" : stored.Material.Trim(),
                Quantity = Math.Max(1, stored.Quantity),
                PricePerUnit = Math.Max(0m, stored.PricePerUnit),
                Notes = stored.Notes,
                AddedAt = DateTime.UtcNow.ToString("O")
            };
            data.Nozzles.Add(addedNozzle);
        }
        data.ShoppingList.RemoveAll(s => s.Id == stored.Id);
        if (!SaveDataOnly())
        {
            if (addedSpool is not null) data.Spools.RemoveAll(s => s.Id == addedSpool.Id);
            if (addedNozzle is not null) data.Nozzles.RemoveAll(n => n.Id == addedNozzle.Id);
            data.ShoppingList.Add(stored);
            undoStack.RemoveAt(undoStack.Count - 1);
            UpdateUndoButton();
            return;
        }
        RefreshViews();
    }

    private void PushUndo(string label)
    {
        undoStack.Add(new UndoEntry { Label = label, Data = EmbeddedStore.Clone(data) });
        if (undoStack.Count > MaxUndoDepth) undoStack.RemoveAt(0);
        UpdateUndoButton();
    }

    private void UpdateUndoButton()
    {
        if (undoButton is null) return;
        var canUndo = undoStack.Count > 0;
        undoButton.Enabled = canUndo;
        undoButton.ForeColor = canUndo ? text : Color.FromArgb(105, 105, 112);
        tooltips.SetToolTip(undoButton, canUndo ? $"Undo {undoStack[undoStack.Count - 1].Label} (Ctrl+Z)" : "Nothing to undo");
    }

    private void UndoLastAction()
    {
        if (undoStack.Count == 0) return;
        var index = undoStack.Count - 1;
        var entry = undoStack[index];
        undoStack.RemoveAt(index);
        var current = data;
        data = EmbeddedStore.Clone(entry.Data);
        if (!SaveDataOnly())
        {
            data = current;
            undoStack.Add(entry);
            UpdateUndoButton();
            return;
        }
        RefreshViews();
        UpdateUndoButton();
        UpdateStatus("●  UNDID: " + entry.Label.ToUpperInvariant());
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
            UpdateStatus("●  BACKUP EXPORTED TO " + dialog.FileName);
            MessageBox.Show(this, "Backup exported to:\n\n" + dialog.FileName +
                "\n\nKeep this file safe. You can restore it later with Import backup… on the Overview tab.",
                "Export backup", MessageBoxButtons.OK, MessageBoxIcon.Information);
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
                $"Import “{Path.GetFileName(dialog.FileName)}”?\n\n{imported.Spools.Count} filament entries, {imported.Nozzles.Count} nozzle entries, {imported.ShoppingList.Count} shopping items.\n\nYour current inventory will be replaced. It is automatically backed up first, and you can also use Undo.",
                "Import backup", MessageBoxButtons.YesNo, MessageBoxIcon.Warning) != DialogResult.Yes) return;

        PushUndo("import backup file");
        var previous = data;
        data = imported;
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

    private void AddLowStockToShoppingList()
    {
        var added = new List<ShoppingItem>();
        var alreadyOnList = 0;
        foreach (var spool in data.Spools.Where(IsLowStock).OrderBy(s => s.Brand).ThenBy(s => s.Type).ThenBy(s => s.Color))
        {
            if (data.ShoppingList.Any(item =>
                    item.Category.Equals("Filament", StringComparison.OrdinalIgnoreCase) &&
                    SameText(item.Brand, spool.Brand) &&
                    SameText(item.Type, spool.Type) &&
                    SameText(item.Color, spool.Color) &&
                    SameText(item.Diameter, spool.Diameter)))
            {
                alreadyOnList++;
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
                AddedAt = DateTime.UtcNow.ToString("O")
            };
            data.ShoppingList.Add(item);
            added.Add(item);
        }
        foreach (var nozzle in data.Nozzles.Where(IsLowStock).OrderBy(n => n.PrinterBrand).ThenBy(n => n.System).ThenBy(n => n.Diameter))
        {
            if (data.ShoppingList.Any(item =>
                    item.Category.Equals("Nozzle", StringComparison.OrdinalIgnoreCase) &&
                    SameText(item.Brand, nozzle.PrinterBrand) &&
                    SameText(item.Type, nozzle.System) &&
                    SameText(item.Diameter, nozzle.Diameter) &&
                    SameText(item.Material, nozzle.Material)))
            {
                alreadyOnList++;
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
                AddedAt = DateTime.UtcNow.ToString("O")
            };
            data.ShoppingList.Add(item);
            added.Add(item);
        }

        if (added.Count == 0)
        {
            MessageBox.Show(this,
                alreadyOnList > 0
                    ? "All low-stock items are already on the shopping list."
                    : "There are no low-stock items right now.",
                "Low-stock items", MessageBoxButtons.OK, MessageBoxIcon.Information);
            return;
        }
        if (!SaveDataOnly())
        {
            var addedIds = new HashSet<Guid>(added.Select(item => item.Id));
            data.ShoppingList.RemoveAll(item => addedIds.Contains(item.Id));
            return;
        }
        PopulateShoppingCards();
        var summary = $"Added {added.Count} low-stock item{(added.Count == 1 ? "" : "s")} to the shopping list.";
        if (alreadyOnList > 0)
            summary += $" {alreadyOnList} item{(alreadyOnList == 1 ? " was" : "s were")} already on the list.";
        MessageBox.Show(this, summary, "Low-stock items", MessageBoxButtons.OK, MessageBoxIcon.Information);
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
        var chosen = form.SelectedBackup;
        var when = chosen.SavedAtUtc.HasValue ? chosen.SavedAtUtc.Value.ToLocalTime().ToString("yyyy-MM-dd HH:mm:ss") : "an unknown time";
        if (MessageBox.Show(this,
                $"Restore the backup from {when}?\n\nYour current inventory will be replaced. It is automatically backed up first, and you can also use Undo.",
                "Restore backup", MessageBoxButtons.YesNo, MessageBoxIcon.Warning) != DialogResult.Yes) return;
        PushUndo("restore backup");
        var previous = data;
        data = EmbeddedStore.Clone(chosen.Data);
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

    private decimal CalculateInventoryValue()
    {
        decimal total = 0;
        foreach (var spool in data.Spools.Where(s => s.Quantity > 0)) total += spool.PricePerSpool * spool.Quantity;
        foreach (var nozzle in data.Nozzles.Where(n => n.Quantity > 0)) total += nozzle.PricePerUnit * nozzle.Quantity;
        return total;
    }

    private void UpdateStatus(string prefix = "●  INVENTORY SAVED WITH THIS APP")
    {
        var parts = new List<string> { prefix };
        var lowStock = data.Spools.Count(IsLowStock) + data.Nozzles.Count(IsLowStock);
        if (lowStock > 0) parts.Add("LOW STOCK: " + lowStock);
        parts.Add("TOTAL VALUE: " + CalculateInventoryValue().ToString("0.00", CultureInfo.CurrentCulture));
        status.Text = string.Join("  ·  ", parts);
    }

    private bool SaveDataOnly()
    {
        try
        {
            EmbeddedStore.Save(data);
            UpdateStatus("●  SAVED WITH THIS APP");
            return true;
        }
        catch (Exception ex)
        {
            MessageBox.Show(this, "Could not save inventory inside the EXE.\n\nUse a writable NTFS drive and ensure the EXE is not blocked by permissions.\n\n" + ex.Message,
                "Save failed", MessageBoxButtons.OK, MessageBoxIcon.Error);
            return false;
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
        PopulateFilamentCards(filamentCards);
        PopulateOverviewList();
    }

    private void SaveAndRefreshNozzles()
    {
        if (!SaveDataOnly()) return;
        RefreshNozzleViews();
    }

    private void RefreshNozzleViews()
    {
        PopulateNozzleCards(nozzleCards);
        PopulateOverviewList();
    }

    private void SaveAndRefreshShopping()
    {
        if (!SaveDataOnly()) return;
        PopulateShoppingCards();
    }

    protected override bool ProcessCmdKey(ref Message msg, Keys keyData)
    {
        if (keyData == (Keys.Control | Keys.Z) && !(ActiveControl is TextBoxBase) && !(ActiveControl is ComboBox))
        {
            UndoLastAction();
            return true;
        }
        if (keyData == (Keys.Control | Keys.F))
        {
            searchBox.Focus();
            searchBox.SelectAll();
            return true;
        }
        if (keyData == (Keys.Control | Keys.N))
        {
            AddForActiveTab();
            return true;
        }
        if (keyData == (Keys.Control | Keys.D1)) { mainTabs.SelectedTab = filamentPage; return true; }
        if (keyData == (Keys.Control | Keys.D2)) { mainTabs.SelectedTab = nozzlePage; return true; }
        if (keyData == (Keys.Control | Keys.D3)) { mainTabs.SelectedTab = overviewPage; return true; }
        if (keyData == (Keys.Control | Keys.D4)) { mainTabs.SelectedTab = shoppingPage; return true; }
        return base.ProcessCmdKey(ref msg, keyData);
    }

    private void AddForActiveTab()
    {
        if (mainTabs.SelectedTab == nozzlePage) AddNozzle();
        else if (mainTabs.SelectedTab == shoppingPage) AddShoppingItem();
        else AddSpool();
    }

    private void ExportOverviewList()
    {
        var spools = data.Spools.Where(s => s.Quantity > 0).OrderBy(s => s.Brand).ThenBy(s => s.Type).ThenBy(s => s.Color).ToList();
        var nozzles = data.Nozzles.Where(n => n.Quantity > 0).OrderBy(n => n.PrinterBrand).ThenBy(n => n.System).ThenBy(n => n.Diameter).ToList();
        if (spools.Count == 0 && nozzles.Count == 0)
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

        var report = new StringBuilder();
        report.AppendLine(programName);
        report.AppendLine($"Inventory list - {exportedAt:yyyy-MM-dd HH:mm}");
        report.AppendLine();
        report.AppendLine("FILAMENT");
        if (spools.Count == 0) report.AppendLine("  (none)");
        foreach (var spool in spools)
        {
            report.AppendLine($"  {spool.Brand} · {spool.Type} · {spool.Color}");
            var details = $"{spool.SpoolWeightGrams:N0} g spool · {spool.Diameter} · Qty: {spool.Quantity}";
            if (spool.Quantity <= 0) details += " · Empty / used up";
            else if (spool.Quantity == 1) details += $" · Remaining: {ActiveSpoolRemaining(spool):N0} g";
            else
            {
                var perSpool = string.Join(", ", spool.SpoolRemainings.Select(grams => grams.ToString("N0") + " g"));
                details += $" · Open spool: {ActiveSpoolRemaining(spool):N0} g · Per spool: {perSpool}";
            }
            report.AppendLine($"    {details}");
            if (spool.PricePerSpool > 0) report.AppendLine($"    Price: {spool.PricePerSpool:0.00} each · Value: {spool.PricePerSpool * spool.Quantity:0.00}");
            if (!string.IsNullOrWhiteSpace(spool.Notes)) report.AppendLine($"    Notes: {spool.Notes}");
        }
        report.AppendLine();
        report.AppendLine("NOZZLES");
        if (nozzles.Count == 0) report.AppendLine("  (none)");
        foreach (var nozzle in nozzles)
        {
            report.AppendLine($"  {nozzle.PrinterBrand} · {nozzle.System}");
            report.AppendLine($"    {nozzle.Diameter} · {nozzle.Material} · Qty: {nozzle.Quantity}");
            if (nozzle.PricePerUnit > 0) report.AppendLine($"    Price: {nozzle.PricePerUnit:0.00} each · Value: {nozzle.PricePerUnit * nozzle.Quantity:0.00}");
            if (!string.IsNullOrWhiteSpace(nozzle.Notes)) report.AppendLine($"    Notes: {nozzle.Notes}");
        }
        report.AppendLine();
        report.AppendLine($"TOTAL INVENTORY VALUE: {CalculateInventoryValue().ToString("0.00", CultureInfo.CurrentCulture)}");

        try
        {
            File.WriteAllText(dialog.FileName, report.ToString(), new UTF8Encoding(true));
        }
        catch (Exception ex)
        {
            MessageBox.Show(this, "Could not export the list.\n\n" + ex.Message, "Export list", MessageBoxButtons.OK, MessageBoxIcon.Error);
            return;
        }

        status.Text = "●  LIST EXPORTED TO " + dialog.FileName;
        MessageBox.Show(this, "List exported to:\n\n" + dialog.FileName, "Export list", MessageBoxButtons.OK, MessageBoxIcon.Information);
    }

}

internal sealed class EntryForm : Form
{
    private readonly TableLayoutPanel table = new() { Dock = DockStyle.Fill, ColumnCount = 2, AutoScroll = true, Padding = new Padding(16) };
    private readonly Dictionary<string, Control> fields = new();
    private readonly Dictionary<string, Label> labels = new();
    private readonly Dictionary<string, int> fieldRows = new();
    private int row;

    public EntryForm(string title)
    {
        Text = title; Width = 430; Height = 600; StartPosition = FormStartPosition.CenterParent;
        FormBorderStyle = FormBorderStyle.FixedDialog; MinimizeBox = false; MaximizeBox = false;
        BackColor = Color.FromArgb(12, 12, 13); ForeColor = Color.FromArgb(246, 246, 247);
        Font = new Font("Segoe UI", 9);
        table.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 42)); table.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 58));
        table.BackColor = BackColor;
        Controls.Add(table);
        var buttons = new FlowLayoutPanel { Dock = DockStyle.Bottom, Height = 58, FlowDirection = FlowDirection.RightToLeft, Padding = new Padding(8), BackColor = Color.FromArgb(23, 23, 25) };
        var save = new Button { Text = "Save", DialogResult = DialogResult.OK, Size = new Size(100, 36), BackColor = Color.FromArgb(247, 247, 248), ForeColor = Color.FromArgb(12, 12, 13), FlatStyle = FlatStyle.Flat, Font = new Font("Segoe UI", 9, FontStyle.Bold) };
        save.FlatAppearance.BorderSize = 0;
        MainForm.MakeRounded(save, 18);
        var cancel = new Button { Text = "Cancel", DialogResult = DialogResult.Cancel, Size = new Size(90, 36), BackColor = Color.FromArgb(39, 39, 42), ForeColor = Color.FromArgb(246, 246, 247), FlatStyle = FlatStyle.Flat };
        cancel.FlatAppearance.BorderColor = Color.FromArgb(58, 58, 62);
        MainForm.MakeRounded(cancel, 18);
        buttons.Controls.Add(save); buttons.Controls.Add(cancel); Controls.Add(buttons); AcceptButton = save; CancelButton = cancel;
    }

    public void AddText(string name, string value = "")
    {
        var control = new TextBox { Text = value, Dock = DockStyle.Fill, BackColor = Color.FromArgb(39, 39, 42), ForeColor = Color.FromArgb(246, 246, 247), BorderStyle = BorderStyle.FixedSingle, Multiline = name == "Notes" };
        AddField(name, control);
    }

    public ComboBox AddCombo(string name, IEnumerable<string> values, string? selected = null)
    {
        var control = new ComboBox { Dock = DockStyle.Fill, DropDownStyle = ComboBoxStyle.DropDown, BackColor = Color.FromArgb(39, 39, 42), ForeColor = Color.FromArgb(246, 246, 247), FlatStyle = FlatStyle.Flat };
        control.Items.AddRange(values.Cast<object>().ToArray());
        if (selected is not null) control.Text = selected;
        AddField(name, control);
        return control;
    }

    public void AddNumber(string name, int value, int min, int max)
    {
        var control = new NumericUpDown { Dock = DockStyle.Fill, Minimum = min, Maximum = max, Value = Math.Min(Math.Max(value, min), max), ThousandsSeparator = true, BackColor = Color.FromArgb(39, 39, 42), ForeColor = Color.FromArgb(246, 246, 247), BorderStyle = BorderStyle.FixedSingle };
        AddField(name, control);
    }

    public void AddMoney(string name, decimal value, decimal min, decimal max)
    {
        var control = new NumericUpDown { Dock = DockStyle.Fill, DecimalPlaces = 2, Increment = 0.5m, Minimum = min, Maximum = max, Value = Math.Min(Math.Max(value, min), max), ThousandsSeparator = true, BackColor = Color.FromArgb(39, 39, 42), ForeColor = Color.FromArgb(246, 246, 247), BorderStyle = BorderStyle.FixedSingle };
        AddField(name, control);
    }

    private void AddField(string name, Control control)
    {
        table.RowCount = row + 1;
        table.RowStyles.Add(new RowStyle(SizeType.Absolute, 48));
        var label = new Label { Text = name, Dock = DockStyle.Fill, TextAlign = ContentAlignment.MiddleLeft, ForeColor = Color.FromArgb(175, 190, 181) };
        table.Controls.Add(label, 0, row);
        control.Margin = new Padding(3, 5, 3, 5);
        table.Controls.Add(control, 1, row);
        fields[name] = control;
        labels[name] = label;
        fieldRows[name] = row;
        row++;
    }

    public void SetFieldVisible(string name, bool visible)
    {
        fields[name].Visible = visible;
        labels[name].Visible = visible;
        table.RowStyles[fieldRows[name]].Height = visible ? 48 : 0;
        table.PerformLayout();
    }

    public string Value(string name) => fields[name] switch { ComboBox c => c.Text.Trim(), TextBox t => t.Text.Trim(), _ => "" };
    public int Number(string name) => fields[name] is NumericUpDown n ? (int)n.Value : 0;
    public decimal Money(string name) => fields[name] is NumericUpDown n ? n.Value : 0m;
}

internal sealed class BackupForm : Form
{
    private readonly ListView list = new();
    public EmbeddedStore.BackupItem? SelectedBackup { get; private set; }

    public BackupForm(List<EmbeddedStore.BackupItem> backups)
    {
        Text = "Inventory backups";
        Width = 590;
        Height = 400;
        MinimumSize = new Size(520, 320);
        StartPosition = FormStartPosition.CenterParent;
        FormBorderStyle = FormBorderStyle.FixedDialog;
        MinimizeBox = false;
        MaximizeBox = false;
        BackColor = Color.FromArgb(12, 12, 13);
        ForeColor = Color.FromArgb(246, 246, 247);
        Font = new Font("Segoe UI", 9);

        var heading = new Label
        {
            Text = "Choose a backup to restore. The current inventory is backed up first.",
            Dock = DockStyle.Top,
            Height = 48,
            TextAlign = ContentAlignment.MiddleLeft,
            Padding = new Padding(16, 0, 16, 0),
            ForeColor = Color.FromArgb(157, 157, 163),
            BackColor = Color.FromArgb(23, 23, 25)
        };
        list.Dock = DockStyle.Fill;
        list.View = View.Details;
        list.FullRowSelect = true;
        list.HideSelection = false;
        list.MultiSelect = false;
        list.HeaderStyle = ColumnHeaderStyle.Nonclickable;
        list.BackColor = Color.FromArgb(39, 39, 42);
        list.ForeColor = Color.FromArgb(246, 246, 247);
        list.BorderStyle = BorderStyle.FixedSingle;
        list.Columns.Add("Saved", 190);
        list.Columns.Add("Filament", 80, HorizontalAlignment.Right);
        list.Columns.Add("Nozzles", 80, HorizontalAlignment.Right);
        list.Columns.Add("Shopping", 80, HorizontalAlignment.Right);
        list.Columns.Add("Generation", 80, HorizontalAlignment.Right);
        foreach (var backup in backups)
        {
            var savedText = backup.SavedAtUtc.HasValue
                ? backup.SavedAtUtc.Value.ToLocalTime().ToString("yyyy-MM-dd HH:mm:ss")
                : "Unknown date";
            var item = new ListViewItem(savedText) { Tag = backup };
            item.SubItems.Add((backup.Data.Spools?.Count ?? 0).ToString());
            item.SubItems.Add((backup.Data.Nozzles?.Count ?? 0).ToString());
            item.SubItems.Add((backup.Data.ShoppingList?.Count ?? 0).ToString());
            item.SubItems.Add(backup.Generation.ToString());
            list.Items.Add(item);
        }
        if (list.Items.Count > 0) list.Items[0].Selected = true;
        list.DoubleClick += (_, _) => AcceptSelection();

        var buttons = new FlowLayoutPanel
        {
            Dock = DockStyle.Bottom,
            Height = 58,
            FlowDirection = FlowDirection.RightToLeft,
            Padding = new Padding(8),
            BackColor = Color.FromArgb(23, 23, 25)
        };
        var restore = new Button
        {
            Text = "Restore selected",
            Size = new Size(130, 36),
            BackColor = Color.FromArgb(247, 247, 248),
            ForeColor = Color.FromArgb(12, 12, 13),
            FlatStyle = FlatStyle.Flat,
            Font = new Font("Segoe UI", 9, FontStyle.Bold)
        };
        restore.FlatAppearance.BorderSize = 0;
        MainForm.MakeRounded(restore, 18);
        restore.Click += (_, _) => AcceptSelection();
        var cancel = new Button
        {
            Text = "Cancel",
            DialogResult = DialogResult.Cancel,
            Size = new Size(90, 36),
            BackColor = Color.FromArgb(39, 39, 42),
            ForeColor = Color.FromArgb(246, 246, 247),
            FlatStyle = FlatStyle.Flat
        };
        cancel.FlatAppearance.BorderColor = Color.FromArgb(58, 58, 62);
        MainForm.MakeRounded(cancel, 18);
        buttons.Controls.Add(restore);
        buttons.Controls.Add(cancel);
        Controls.Add(list);
        Controls.Add(heading);
        Controls.Add(buttons);
        AcceptButton = restore;
        CancelButton = cancel;
    }

    private void AcceptSelection()
    {
        if (list.SelectedItems.Count == 0 || list.SelectedItems[0].Tag is not EmbeddedStore.BackupItem backup) return;
        SelectedBackup = backup;
        DialogResult = DialogResult.OK;
        Close();
    }
}
