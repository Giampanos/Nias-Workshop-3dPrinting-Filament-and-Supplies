using System;
using System.Collections.Generic;
using System.Drawing;
using System.Linq;
using System.Runtime.InteropServices;
using System.Windows.Forms;

namespace NiasWorkshop;

public sealed partial class MainForm : Form
{
    private const int MaxUndoDepth = 20;
    private InventoryData data = new();
    private LowStockSettings settings = SettingsStore.LoadLowStock();
    private readonly TabControl mainTabs = new();
    private Button? undoButton;
    private readonly ToolTip tooltips = new();
    private readonly List<UndoEntry> undoStack = new();
    private readonly HashSet<TabPage> dirtyPages = new();
    private readonly TextBox searchBox = new();
    private readonly ComboBox sortCombo = new Theme.DarkComboBox();
    private readonly ComboBox viewCombo = new Theme.DarkComboBox();
    private readonly Label viewLabel = new();
    private readonly FlowLayoutPanel filterBar = new();
    private readonly Panel filterHost = new();
    private readonly Label footerMeta = new();
    private Label? pageTitleLabel;
    private Label? pageSubtitleLabel;
    private RowStyle? filterRowStyle;
    private readonly System.Windows.Forms.Timer searchTimer = new() { Interval = 180 };
    private readonly System.Windows.Forms.Timer placementTimer = new() { Interval = 700 };
    private readonly Panel contentHost = new();
    private readonly TabPage overviewPage = new("Overview");
    private readonly TabPage filamentPage = new("Filament");
    private readonly TabPage resinPage = new("Resin");
    private readonly TabPage nozzlePage = new("Nozzles");
    private readonly TabPage shoppingPage = new("Shopping list");
    private readonly TabPage historyPage = new("History");
    private readonly TabPage backupSyncPage = new("Backups & File Sync");
    private readonly TabPage aboutPage = new("About");
    private readonly Panel filamentCards = new();
    private readonly Panel resinCards = new();
    private readonly Panel nozzleCards = new();
    private readonly Panel overviewList = new();
    private readonly Panel shoppingCards = new();
    private readonly Panel historyCards = new();
    private readonly Panel backupSyncCards = new();
    private readonly Label status = new();
    private bool synchronizingQuantities;
    private bool applyingViewState;
    private long currentGeneration;
    private DateTime? lastBackupExportUtc;
    private long lastBackupExportGeneration;
    private string? storageIssue;
    private float uiScale = 1f;
    private int lastDeviceDpi = 96;
    private Panel? sidebarPanel;
    private TableLayoutPanel? sidebarLayout;
    private PictureBox? sidebarBrandMark;
    private Label? sidebarBrandName;
    private Label? sidebarBrandTag;
    private FlowLayoutPanel? sidebarMenu;
    private TabPage? lastFilterPage;
    private readonly bool smokeTest;
    private readonly bool skipUpdateCheck;
    private System.Windows.Forms.Timer? smokeTimer;
    private readonly Dictionary<string, TabViewState> viewStates = ViewStateStore.Load();
    private Color ink => Theme.Ink;
    private Color panel => Theme.Panel;
    private Color panelRaised => Theme.Raised;
    private Color line => Theme.Line;
    private Color text => Theme.Text;
    private Color muted => Theme.Muted;
    private Color green => Theme.Accent;

    private sealed class UndoEntry
    {
        public string Label { get; set; } = "";
        public InventoryData Data { get; set; } = new();
    }

    public MainForm() : this(false)
    {
    }

    internal MainForm(bool smokeTest, bool skipUpdateCheck = false)
    {
        this.smokeTest = smokeTest;
        this.skipUpdateCheck = skipUpdateCheck;
        uiScale = DetectUiScale();
        lastDeviceDpi = (int)Math.Round(uiScale * 96f);
        // Static controls scale with the monitor; S() covers rows created later.
        AutoScaleDimensions = new SizeF(96F, 96F);
        AutoScaleMode = AutoScaleMode.Dpi;
        var loaded = EmbeddedStore.LoadWithStatus();
        if (!smokeTest) loaded = TryRecoverFromBackups(loaded);
        data = loaded.Data;
        currentGeneration = loaded.Generation;
        lastLocalChangeUtc = loaded.SavedAtUtc.HasValue
            ? new DateTimeOffset(DateTime.SpecifyKind(loaded.SavedAtUtc.Value.ToUniversalTime(), DateTimeKind.Utc))
            : null;
        var remembered = InventoryMemory.Load();
        lastBackupExportUtc = remembered?.LastBackupExportUtc;
        lastBackupExportGeneration = remembered?.LastBackupExportGeneration ?? 0;
        storageIssue = StorageChecks.DescribeIssue(Application.ExecutablePath);
        settings = SettingsStore.LoadLowStock();
        Text = "Nias Workshop 3D Printing Filament & Supplies";
        WindowAppearance.Attach(this);
        MinimumSize = new Size(S(900), S(600));
        var savedPlacement = WindowPlacementStore.Load();
        if (savedPlacement is not null)
        {
            StartPosition = FormStartPosition.Manual;
            Bounds = savedPlacement.Bounds;
            if (savedPlacement.Maximized) WindowState = FormWindowState.Maximized;
        }
        else
        {
            StartPosition = FormStartPosition.CenterScreen;
            Size = ComputeStartupSize(Screen.PrimaryScreen?.WorkingArea ?? new Rectangle(0, 0, 2240, 1480));
        }
        BackColor = ink;
        Font = Theme.BodyFont;
        ForeColor = text;
        DoubleBuffered = true;
        BuildUi();
        SetupGoogleDriveSync();
        ApplyViewState(PageKey(filamentPage));
        lastFilterPage = mainTabs.SelectedTab;
        RefreshViews();
        Shown += (_, _) =>
        {
            if (smokeTest)
            {
                smokeTimer = new System.Windows.Forms.Timer { Interval = 1200 };
                smokeTimer.Tick += (_, _) =>
                {
                    smokeTimer?.Stop();
                    smokeTimer?.Dispose();
                    smokeTimer = null;
                    Close();
                };
                smokeTimer.Start();
                return;
            }
            CheckInventoryStreams(loaded);
            if (!skipUpdateCheck && checkForUpdates) StartStartupUpdateCheck();
            StartGoogleDriveSync();
        };
        Resize += (_, _) => SchedulePlacementSave();
        Move += (_, _) => SchedulePlacementSave();
        placementTimer.Tick += (_, _) =>
        {
            placementTimer.Stop();
            if (Visible && WindowState != FormWindowState.Minimized) WindowPlacementStore.Save(this);
        };
        FormClosed += (_, _) =>
        {
            searchTimer.Stop();
            placementTimer.Stop();
            DisposeGoogleDriveSync();
            smokeTimer?.Stop();
            smokeTimer?.Dispose();
            smokeTimer = null;
            if (!smokeTest)
            {
                PersistFilterState(mainTabs.SelectedTab);
                ViewStateStore.Save(viewStates);
                WindowPlacementStore.Save(this);
            }
        };
    }

    private static float DetectUiScale()
    {
        try
        {
            using var graphics = Graphics.FromHwnd(IntPtr.Zero);
            return Math.Max(1f, graphics.DpiX / 96f);
        }
        catch (Exception ex) when (ex is ArgumentException || ex is System.Runtime.InteropServices.ExternalException || ex is InvalidOperationException)
        {
            return 1f;
        }
    }

    internal int S(int value) => DpiScale.Apply(value, (int)Math.Round(uiScale * 96f));

    protected override void OnDpiChanged(DpiChangedEventArgs e)
    {
        base.OnDpiChanged(e);
        if (lastDeviceDpi <= 0 || e.DeviceDpiNew <= 0) return;
        var change = e.DeviceDpiNew / (float)lastDeviceDpi;
        lastDeviceDpi = e.DeviceDpiNew;
        uiScale = DpiScale.Factor(e.DeviceDpiNew);
        if (Math.Abs(change - 1f) > 0.01f) Scale(new SizeF(change, change));
        LayoutSidebar();
        ResizeListRows(filamentCards);
        ResizeListRows(resinCards);
        ResizeListRows(nozzleCards);
        ResizeListRows(overviewList);
        ResizeListRows(shoppingCards);
        ResizeListRows(historyCards);
        ResizeListRows(backupSyncCards);
        LayoutAboutPage();
        RefreshViews();
    }

    private static EmbeddedStore.LoadResult TryRecoverFromBackups(EmbeddedStore.LoadResult loaded)
    {
        if (loaded.HasInventoryStreams) return loaded;
        List<EmbeddedStore.BackupItem> backups;
        try
        {
            backups = EmbeddedStore.ListBackups();
        }
        catch (Exception ex) when (ex is System.IO.IOException || ex is UnauthorizedAccessException || ex is ArgumentException)
        {
            return loaded;
        }
        if (backups.Count == 0) return loaded;
        var newest = backups[0];
        var when = newest.SavedAtUtc?.ToLocalTime().ToString("yyyy-MM-dd HH:mm") ?? "an unknown time";
        var summary = $"{newest.Data.Spools.Count} filament, {newest.Data.ResinBottles.Count} resin, {newest.Data.Nozzles.Count} nozzle and {newest.Data.ShoppingList.Count} shopping entr{(newest.Data.ShoppingList.Count == 1 ? "y" : "ies")}";
        var choice = MessageBox.Show(
            "This EXE has no readable inventory data, but built-in backups were found.\n\n" +
            $"Newest backup: {when}\n({summary})\n\n" +
            "Restore this backup now?\n\nYes = restore it and save it as the current inventory\nNo = start with an empty inventory",
            "Recover inventory", MessageBoxButtons.YesNo, MessageBoxIcon.Warning, MessageBoxDefaultButton.Button1);
        if (choice != DialogResult.Yes) return loaded;
        var restored = BackupOperations.PrepareRestore(newest);
        HistoryOperations.RecordRestore(restored, $"Recovered automatically from a built-in backup saved {when}");
        try
        {
            var generation = EmbeddedStore.Save(restored);
            return new EmbeddedStore.LoadResult
            {
                Data = restored,
                Generation = generation,
                HasInventoryStreams = true,
                HasStreamData = true
            };
        }
        catch (Exception ex)
        {
            MessageBox.Show("The backup was read but could not be saved into the EXE.\n\n" + ex.Message,
                "Recover inventory", MessageBoxButtons.OK, MessageBoxIcon.Error);
            return loaded;
        }
    }

    private string PageKey(TabPage page) =>
        page == resinPage ? "resin" :
        page == nozzlePage ? "nozzles" :
        page == overviewPage ? "overview" :
        page == shoppingPage ? "shopping" :
        page == historyPage ? "history" :
        page == backupSyncPage ? "backups" :
        page == aboutPage ? "about" : "filament";

    private TabViewState CurrentViewState()
    {
        var state = new TabViewState
        {
            Search = searchBox.Text,
            SortIndex = Math.Max(0, sortCombo.SelectedIndex),
            ViewIndex = Math.Max(0, viewCombo.SelectedIndex)
        };
        return ViewStateStore.Sanitize(state);
    }

    private void PersistFilterState(TabPage? page)
    {
        if (page is null || applyingViewState) return;
        viewStates[PageKey(page)] = CurrentViewState();
    }

    private void ApplyViewState(string key)
    {
        if (!viewStates.TryGetValue(key, out var state) || state is null) return;
        ViewStateStore.Sanitize(state);
        applyingViewState = true;
        try
        {
            searchTimer.Stop();
            searchBox.Text = state.Search;
            sortCombo.SelectedIndex = Math.Min(Math.Max(0, state.SortIndex), sortCombo.Items.Count - 1);
            viewCombo.SelectedIndex = Math.Min(Math.Max(0, state.ViewIndex), viewCombo.Items.Count - 1);
        }
        finally
        {
            applyingViewState = false;
        }
    }

    private void SchedulePlacementSave()
    {
        if (smokeTest || !Visible || !IsHandleCreated) return;
        placementTimer.Stop();
        placementTimer.Start();
    }

    private int InventoryItemCount => data.Spools.Count + data.ResinBottles.Count + data.Nozzles.Count + data.ShoppingList.Count;

    private bool BackupDue() =>
        BackupReminder.ShouldRemind(lastBackupExportUtc, lastBackupExportGeneration, currentGeneration, InventoryItemCount, DateTime.UtcNow);

    private string BackupDueText() => BackupReminder.Describe(lastBackupExportUtc, DateTime.UtcNow);

    internal static Size ComputeStartupSize(Rectangle workingArea)
    {
        const int preferredWidth = 2240;
        const int preferredHeight = 1480;
        if (workingArea.Width <= 0 || workingArea.Height <= 0)
            return new Size(preferredWidth, preferredHeight);
        var maxWidth = Math.Max(900, (int)Math.Floor(workingArea.Width * 0.95));
        var maxHeight = Math.Max(600, (int)Math.Floor(workingArea.Height * 0.95));
        return new Size(Math.Min(preferredWidth, maxWidth), Math.Min(preferredHeight, maxHeight));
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
        if (remembered.ResinCount > 0)
            parts.Add(remembered.ResinCount + (remembered.ResinCount == 1 ? " resin entry" : " resin entries"));
        if (remembered.NozzleCount > 0)
            parts.Add(remembered.NozzleCount + (remembered.NozzleCount == 1 ? " nozzle entry" : " nozzle entries"));
        if (remembered.ShoppingCount > 0)
            parts.Add(remembered.ShoppingCount + (remembered.ShoppingCount == 1 ? " shopping item" : " shopping items"));
        var summary = parts.Count > 0 ? string.Join(", ", parts) : "inventory data";
        var backupLine = remembered.LastBackupExportUtc.HasValue
            ? $"Last manual backup export: {remembered.LastBackupExportUtc.Value.ToLocalTime():yyyy-MM-dd HH:mm}."
            : "No manual backup export has been recorded on this PC yet.";

        MessageBox.Show(this,
            "This EXE currently has no attached inventory data.\n\n" +
            $"Nias Workshop last saw inventory at:\n{remembered.LastPath}\n({summary})\n\n" +
            backupLine + "\n\n" +
            "If you copied or replaced this EXE, Windows may have left its inventory data streams behind. " +
            "Open the original EXE from that location, or use Import Backup on the Backups & File Sync tab to restore a backup file you exported earlier.\n\n" +
            "If this is a new empty inventory, you can ignore this message.",
            "Inventory data not found", MessageBoxButtons.OK, MessageBoxIcon.Warning);
    }

    private void BuildUi()
    {
        Theme.EnableDarkTheme(this);

        // ── Left sidebar (Surface) ────────────────────────────────────────
        var sidebar = new Panel { Dock = DockStyle.Fill, BackColor = panel };
        sidebar.Paint += (_, e) =>
        {
            using var pen = new Pen(line);
            e.Graphics.DrawLine(pen, sidebar.Width - 1, 0, sidebar.Width - 1, sidebar.Height);
        };
        var sidebarLayout = new TableLayoutPanel
        {
            Dock = DockStyle.Fill, BackColor = panel, ColumnCount = 1, RowCount = 3,
            Margin = Padding.Empty, Padding = Padding.Empty
        };
        sidebarLayout.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 100));
        sidebarLayout.RowStyles.Add(new RowStyle(SizeType.Absolute, 196));
        sidebarLayout.RowStyles.Add(new RowStyle(SizeType.Percent, 100));
        sidebarLayout.RowStyles.Add(new RowStyle(SizeType.Absolute, 118));
        sidebar.Controls.Add(sidebarLayout);

        var brandPanel = new Panel { Dock = DockStyle.Fill, BackColor = panel };
        var brandMark = new PictureBox
        {
            Location = new Point(76, 14), Size = new Size(128, 128), BackColor = panel,
            SizeMode = PictureBoxSizeMode.Zoom, AccessibleName = "Nias Workshop logo", TabStop = false
        };
        try
        {
            using var stream = typeof(MainForm).Assembly.GetManifestResourceStream("NiasWorkshop.brand-mark.png");
            if (stream is not null)
                using (var image = Image.FromStream(stream))
                    brandMark.Image = new Bitmap(image);
        }
        catch (Exception ex) when (ex is ArgumentException || ex is System.IO.IOException || ex is InvalidOperationException || ex is ExternalException)
        {
        }
        var brandName = new Label
        {
            Text = "Nias Workshop", Location = new Point(0, 148), Size = new Size(280, 24),
            ForeColor = text, BackColor = panel, Font = Theme.DialogHeadingFont,
            TextAlign = ContentAlignment.MiddleCenter, UseMnemonic = false
        };
        var brandTag = new Label
        {
            Text = "3D PRINTING INVENTORY", Location = new Point(0, 174), Size = new Size(280, 14),
            ForeColor = green, BackColor = panel, Font = Theme.SmallSemiboldFont,
            TextAlign = ContentAlignment.MiddleCenter, UseMnemonic = false
        };
        brandPanel.Controls.AddRange([brandMark, brandName, brandTag]);
        sidebarLayout.Controls.Add(brandPanel, 0, 0);

        const int menuSide = 41;
        var menu = new FlowLayoutPanel
        {
            Dock = DockStyle.Fill, BackColor = panel, FlowDirection = FlowDirection.TopDown,
            WrapContents = false, Padding = new Padding(menuSide, 6, 0, 0), AutoScroll = false
        };
        sidebarLayout.Controls.Add(menu, 0, 1);
        menu.Controls.Add(new Label
        {
            Text = "INVENTORY", Width = 198, Height = 28, ForeColor = Theme.Subtle, BackColor = panel,
            Padding = new Padding(10, 8, 0, 0), Font = Theme.SmallSemiboldFont, UseMnemonic = false
        });

        Button MakeNavButton(string text, string label, TabPage page, string shortcut)
        {
            var button = new Button
            {
                Text = text, Width = 198, Height = 45, Margin = new Padding(0, 2, 0, 2),
                FlatStyle = FlatStyle.Flat, BackColor = panel, ForeColor = muted, Font = Theme.BodyFont,
                TextAlign = ContentAlignment.MiddleLeft, Padding = new Padding(10, 0, 4, 0),
                Cursor = Cursors.Hand, UseMnemonic = false, UseVisualStyleBackColor = false,
                AutoEllipsis = true, AccessibleName = label + " tab"
            };
            button.FlatAppearance.BorderColor = line;
            button.FlatAppearance.BorderSize = 1;
            button.FlatAppearance.MouseOverBackColor = Theme.Hover;
            button.FlatAppearance.MouseDownBackColor = Theme.Pressed;
            AddFocusCue(button);
            button.Click += (_, _) => mainTabs.SelectedTab = page;
            tooltips.SetToolTip(button, label + " (" + shortcut + ")");
            return button;
        }
        var filamentNav = MakeNavButton("\u25C8   Filament", "Filament", filamentPage, "Ctrl+1");
        var resinNav = MakeNavButton("\u25CE   Resin", "Resin", resinPage, "Ctrl+2");
        var nozzleNav = MakeNavButton("\u25A6   Nozzles", "Nozzles", nozzlePage, "Ctrl+3");
        var overviewNav = MakeNavButton("\u25A4   Overview", "Overview", overviewPage, "Ctrl+4");
        var shoppingNav = MakeNavButton("\u25A3   Shopping list", "Shopping list", shoppingPage, "Ctrl+5");
        var historyNav = MakeNavButton("\u25D4   History", "History", historyPage, "Ctrl+6");
        var backupSyncNav = MakeNavButton("\u21C4  Backups & File Sync", "Backups & File Sync", backupSyncPage, "Ctrl+7");
        // Keep the final pair (Backups & File Sync + About) visually grouped and
        // spaced below the inventory and history tabs.
        backupSyncNav.Margin = new Padding(0, 48, 0, 2);
        var aboutNav = MakeNavButton("\u24D8   About", "About", aboutPage, "Ctrl+8");
        menu.Controls.AddRange([filamentNav, resinNav, nozzleNav, overviewNav, shoppingNav, historyNav, backupSyncNav, aboutNav]);

        var privacy = new Label
        {
            Text = "\u25CF  PRIVATE BY DESIGN\r\n\r\nLocal inventory.\r\nStored inside this EXE.",
            Dock = DockStyle.Fill, BackColor = panel, ForeColor = green,
            Padding = new Padding(menuSide, 6, 12, 4), Font = Theme.RowDetailFont, UseMnemonic = false
        };
        sidebarLayout.Controls.Add(privacy, 0, 2);
        sidebarPanel = sidebar;
        this.sidebarLayout = sidebarLayout;
        sidebarBrandMark = brandMark;
        sidebarBrandName = brandName;
        sidebarBrandTag = brandTag;
        sidebarMenu = menu;
        sidebar.Resize += (_, _) => LayoutSidebar();

        // ── Workspace ─────────────────────────────────────────────────────
        var workspace = new TableLayoutPanel
        {
            Dock = DockStyle.Fill, BackColor = ink, ColumnCount = 1, RowCount = 4,
            Margin = Padding.Empty, Padding = Padding.Empty
        };
        workspace.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 100));
        workspace.RowStyles.Add(new RowStyle(SizeType.Absolute, 120));
        filterRowStyle = new RowStyle(SizeType.Absolute, 52);
        workspace.RowStyles.Add(filterRowStyle);
        workspace.RowStyles.Add(new RowStyle(SizeType.Percent, 100));
        workspace.RowStyles.Add(new RowStyle(SizeType.Absolute, 28));

        var header = new Panel { Dock = DockStyle.Fill, BackColor = ink, Padding = new Padding(25, 15, 25, 8) };
        workspace.Controls.Add(header, 0, 0);
        var eyebrow = new Label
        {
            Text = "NIAS WORKSHOP  /  3D PRINTING INVENTORY", AutoSize = true, UseMnemonic = false,
            Location = new Point(25, 15), ForeColor = green, BackColor = ink, Font = Theme.SmallSemiboldFont
        };
        pageTitleLabel = new Label
        {
            Text = "Filament inventory", AutoSize = true, UseMnemonic = false, Location = new Point(25, 34),
            ForeColor = text, BackColor = ink, Font = Theme.PageTitleFont
        };
        pageSubtitleLabel = new Label
        {
            Text = "", AutoSize = true, MaximumSize = new Size(760, 0), UseMnemonic = false,
            Location = new Point(26, 84), ForeColor = muted, BackColor = ink, Font = Theme.BodyFont
        };
        header.Controls.AddRange([eyebrow, pageTitleLabel, pageSubtitleLabel]);

        // Filter row: shared search/sort/stock filter under the header.
        filterHost.Dock = DockStyle.Fill;
        filterHost.BackColor = ink;
        filterHost.Padding = new Padding(25, 0, 25, 8);
        filterHost.Margin = Padding.Empty;
        workspace.Controls.Add(filterHost, 0, 1);
        filterBar.Dock = DockStyle.Fill;
        filterBar.BackColor = ink;
        filterBar.Padding = Padding.Empty;
        filterBar.WrapContents = false;
        filterHost.Controls.Add(filterBar);
        var searchLabel = new Label { Text = "Search", ForeColor = muted, Font = Theme.SmallSemiboldFont, AutoSize = true, Margin = new Padding(0, 14, 7, 0), UseMnemonic = false };
        searchBox.Width = 230;
        searchBox.Margin = new Padding(0, 8, 18, 0);
        searchBox.BackColor = panel;
        searchBox.ForeColor = text;
        searchBox.BorderStyle = BorderStyle.FixedSingle;
        searchBox.Font = Theme.BodyFont;
        searchBox.AccessibleName = "Search inventory and shopping list";
        Theme.EnableDarkTheme(searchBox);
        var sortLabel = new Label { Text = "Sort", ForeColor = muted, Font = Theme.SmallSemiboldFont, AutoSize = true, Margin = new Padding(0, 14, 7, 0), UseMnemonic = false };
        sortCombo.DropDownStyle = ComboBoxStyle.DropDownList;
        sortCombo.Width = 176;
        sortCombo.Margin = new Padding(0, 8, 18, 0);
        sortCombo.BackColor = panel;
        sortCombo.ForeColor = text;
        sortCombo.FlatStyle = FlatStyle.Flat;
        sortCombo.Font = Theme.BodyFont;
        sortCombo.AccessibleName = "Sort items";
        sortCombo.Items.AddRange(new object[] { "Brand (A–Z)", "Type (A–Z)", "Quantity (high–low)", "Quantity (low–high)", "Recently added" });
        sortCombo.SelectedIndex = 0;
        Theme.EnableDarkTheme(sortCombo);
        viewLabel.Text = "Show";
        viewLabel.ForeColor = muted;
        viewLabel.Font = Theme.SmallSemiboldFont;
        viewLabel.AutoSize = true;
        viewLabel.Margin = new Padding(0, 14, 7, 0);
        viewLabel.UseMnemonic = false;
        viewCombo.DropDownStyle = ComboBoxStyle.DropDownList;
        viewCombo.Width = 160;
        viewCombo.Margin = new Padding(0, 8, 18, 0);
        viewCombo.BackColor = panel;
        viewCombo.ForeColor = text;
        viewCombo.FlatStyle = FlatStyle.Flat;
        viewCombo.Font = Theme.BodyFont;
        viewCombo.AccessibleName = "Show stock filter";
        viewCombo.Items.AddRange(new object[] { "In stock", "Empty / used up", "All items" });
        viewCombo.SelectedIndex = 0;
        Theme.EnableDarkTheme(viewCombo);
        filterBar.Controls.AddRange(new Control[] { searchLabel, searchBox, sortLabel, sortCombo, viewLabel, viewCombo });
        searchBox.TextChanged += (_, _) => { searchTimer.Stop(); searchTimer.Start(); };
        searchTimer.Tick += (_, _) => { searchTimer.Stop(); RefreshViews(); };
        sortCombo.SelectedIndexChanged += (_, _) => { if (sortCombo.SelectedIndex >= 0) RefreshViews(); };
        viewCombo.SelectedIndexChanged += (_, _) => { if (viewCombo.SelectedIndex >= 0) RefreshViews(); };

        contentHost.Dock = DockStyle.Fill;
        contentHost.BackColor = ink;
        contentHost.Margin = Padding.Empty;
        workspace.Controls.Add(contentHost, 0, 2);
        mainTabs.Appearance = TabAppearance.FlatButtons;
        mainTabs.SizeMode = TabSizeMode.Fixed;
        mainTabs.ItemSize = new Size(0, 1);
        mainTabs.Padding = Point.Empty;
        mainTabs.Margin = Padding.Empty;
        mainTabs.BackColor = ink;
        mainTabs.Location = new Point(-2, -2);
        mainTabs.Size = new Size(100, 100);
        Theme.EnableDarkTheme(mainTabs);
        foreach (var page in new[] { filamentPage, resinPage, nozzlePage, overviewPage, shoppingPage, historyPage, backupSyncPage, aboutPage })
        {
            page.BackColor = ink;
            page.ForeColor = text;
            page.Padding = Padding.Empty;
            page.UseVisualStyleBackColor = false;
            mainTabs.TabPages.Add(page);
        }
        mainTabs.SelectedIndex = 0;
        contentHost.Controls.Add(mainTabs);
        // The tab pages are switched from the sidebar; the TabControl only hosts
        // them. Pushing it slightly past the content area lets the pages cover
        // every edge, and clipping to the page area hides the classic border.
        var tabBleed = S(5);
        void FitTabs()
        {
            mainTabs.Bounds = new Rectangle(-tabBleed, -tabBleed, contentHost.ClientSize.Width + tabBleed * 2, contentHost.ClientSize.Height + tabBleed * 2);
            mainTabs.Region = new Region(mainTabs.DisplayRectangle);
        }
        contentHost.Resize += (_, _) => FitTabs();

        // Footer: undo + live status on the left, version/privacy line on the right.
        undoButton = Theme.MakeButton("Undo", ink, Theme.Disabled);
        undoButton.Size = new Size(64, 22);
        undoButton.Margin = new Padding(18, 3, 6, 3);
        undoButton.Font = Theme.SmallSemiboldFont;
        undoButton.AccessibleName = "Undo last action";
        AddFocusCue(undoButton);
        // Windows dims disabled button text almost to black on the dark shell;
        // repaint it in the palette's subtle tone so the control stays legible.
        undoButton.Paint += (_, e) =>
        {
            if (undoButton.Enabled) return;
            TextRenderer.DrawText(e.Graphics, undoButton.Text, undoButton.Font, undoButton.ClientRectangle, Theme.Subtle,
                TextFormatFlags.HorizontalCenter | TextFormatFlags.VerticalCenter | TextFormatFlags.NoPrefix);
        };
        undoButton.Click += (_, _) => UndoLastAction();
        var footerLayout = new TableLayoutPanel
        {
            Dock = DockStyle.Fill, BackColor = ink, ColumnCount = 3, RowCount = 1,
            Margin = Padding.Empty, Padding = Padding.Empty
        };
        footerLayout.ColumnStyles.Add(new ColumnStyle(SizeType.AutoSize));
        footerLayout.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 100));
        footerLayout.ColumnStyles.Add(new ColumnStyle(SizeType.AutoSize));
        footerLayout.RowStyles.Add(new RowStyle(SizeType.Percent, 100));
        status.Text = "●  INVENTORY SAVED WITH THIS APP";
        status.Dock = DockStyle.Fill;
        status.ForeColor = muted;
        status.BackColor = ink;
        status.Font = Theme.SmallFont;
        status.TextAlign = ContentAlignment.MiddleLeft;
        status.Padding = new Padding(8, 0, 10, 0);
        status.AutoEllipsis = true;
        status.UseMnemonic = false;
        footerMeta.Text = $"v{AppInfo.ReleaseVersion()}  •  OFFLINE BY DESIGN  •  YOUR DATA STAYS HERE";
        footerMeta.Dock = DockStyle.Fill;
        footerMeta.AutoSize = true;
        footerMeta.ForeColor = muted;
        footerMeta.BackColor = ink;
        footerMeta.Font = Theme.FooterFont;
        footerMeta.TextAlign = ContentAlignment.MiddleRight;
        footerMeta.Padding = new Padding(0, 0, 25, 0);
        footerMeta.UseMnemonic = false;
        footerLayout.Controls.Add(undoButton, 0, 0);
        footerLayout.Controls.Add(status, 1, 0);
        footerLayout.Controls.Add(footerMeta, 2, 0);
        workspace.Controls.Add(footerLayout, 0, 3);

        // ── Shell: fixed 280px sidebar + fluid workspace ──────────────────
        var shell = new TableLayoutPanel
        {
            Dock = DockStyle.Fill, BackColor = ink, ColumnCount = 2, RowCount = 1,
            Margin = Padding.Empty, Padding = Padding.Empty
        };
        shell.ColumnStyles.Add(new ColumnStyle(SizeType.Absolute, 280));
        shell.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 100));
        shell.RowStyles.Add(new RowStyle(SizeType.Percent, 100));
        Controls.Add(shell);
        shell.Controls.Add(sidebar, 0, 0);
        shell.Controls.Add(workspace, 1, 0);

        void UpdateNavigation()
        {
            foreach (var (button, navPage) in new[]
            {
                (filamentNav, filamentPage),
                (resinNav, resinPage),
                (nozzleNav, nozzlePage),
                (overviewNav, overviewPage),
                (shoppingNav, shoppingPage),
                (historyNav, historyPage),
                (backupSyncNav, backupSyncPage),
                (aboutNav, aboutPage)
            })
            {
                var active = mainTabs.SelectedTab == navPage;
                button.BackColor = active ? Theme.SelectedBg : panel;
                button.ForeColor = active ? green : muted;
                button.FlatAppearance.MouseOverBackColor = active ? Theme.SelectedBg : Theme.Hover;
            }

            var page = mainTabs.SelectedTab;
            string titleText, subtitleText;
            if (page == resinPage)
            {
                titleText = "Resin inventory";
                subtitleText = "Track SLA resin bottles, remaining grams, low-stock levels, and projected run-out dates.";
            }
            else if (page == nozzlePage)
            {
                titleText = "Nozzle inventory";
                subtitleText = "Keep printer brands, systems, diameters, materials, and quantities in one place.";
            }
            else if (page == overviewPage)
            {
                titleText = "Inventory overview";
                subtitleText = "Every spool, resin bottle and nozzle at a glance, with export, print, backup, and settings tools.";
            }
            else if (page == shoppingPage)
            {
                titleText = "Shopping list";
                subtitleText = "Plan purchases, estimate costs, and mark items as bought when they arrive.";
            }
            else if (page == historyPage)
            {
                titleText = "Usage history";
                subtitleText = "Lifetime filament and resin used, spend, monthly usage, and the latest 500 recorded events.";
            }
            else if (page == backupSyncPage)
            {
                titleText = "Backups & File Sync";
                subtitleText = "Protect inventory with backups and keep it in sync with the companion Android app through Google Drive.";
            }
            else if (page == aboutPage)
            {
                titleText = "About";
                subtitleText = "Application information, credits, updates, and project links.";
            }
            else
            {
                titleText = "Filament inventory";
                subtitleText = "Track spools, remaining grams, low-stock levels, and projected run-out dates.";
            }
            if (pageTitleLabel is not null) pageTitleLabel.Text = titleText;
            if (pageSubtitleLabel is not null) pageSubtitleLabel.Text = subtitleText;
            UpdateFilterBar();
            if (page == aboutPage) LayoutAboutPage();
        }
        mainTabs.SelectedIndexChanged += (_, _) =>
        {
            PersistFilterState(lastFilterPage);
            lastFilterPage = mainTabs.SelectedTab;
            if (mainTabs.SelectedTab is TabPage selected) ApplyViewState(PageKey(selected));
            UpdateNavigation();
            RefreshVisiblePage();
        };
        UpdateNavigation();
        FitTabs();

        SetupCards(filamentCards);
        SetupCards(resinCards);
        SetupCards(nozzleCards);
        SetupCards(overviewList);
        SetupCards(shoppingCards);
        SetupCards(historyCards);
        SetupCards(backupSyncCards);

        // Primary add actions sit directly above each list's section heading;
        // the cards fill the remaining page area below.
        var filamentToolbar = MakePageToolbar();
        filamentToolbar.Controls.Add(MakePrimaryButton("＋  Add filament", (_, _) => AddSpool()));
        filamentPage.Controls.Add(filamentCards);
        filamentPage.Controls.Add(filamentToolbar);

        var resinToolbar = MakePageToolbar();
        resinToolbar.Controls.Add(MakePrimaryButton("＋  Add resin", (_, _) => AddResin()));
        resinPage.Controls.Add(resinCards);
        resinPage.Controls.Add(resinToolbar);

        var nozzleToolbar = MakePageToolbar();
        nozzleToolbar.Controls.Add(MakePrimaryButton("＋  Add nozzle", (_, _) => AddNozzle()));
        nozzlePage.Controls.Add(nozzleCards);
        nozzlePage.Controls.Add(nozzleToolbar);

        var overviewToolbar = MakePageToolbar();
        overviewToolbar.Controls.Add(MakeSecondaryButton("Export list", (_, _) => ExportOverviewList()));
        overviewToolbar.Controls.Add(MakeSecondaryButton("Export CSV", (_, _) => ExportOverviewCsv()));
        overviewToolbar.Controls.Add(MakeSecondaryButton("Print list", (_, _) => PrintInventoryList()));
        overviewToolbar.Controls.Add(MakeSecondaryButton("Print labels", (_, _) => PrintSpoolLabels()));
        overviewToolbar.Controls.Add(MakeSecondaryButton("Add low-stock to list", (_, _) => AddLowStockToShoppingList()));
        overviewToolbar.Controls.Add(MakeSecondaryButton("Settings", (_, _) => OpenSettings()));
        overviewPage.Controls.Add(overviewList);
        overviewPage.Controls.Add(overviewToolbar);

        var shoppingToolbar = MakePageToolbar();
        shoppingToolbar.Controls.Add(MakeSecondaryButton("＋  Add shopping item", (_, _) => AddShoppingItem()));
        shoppingToolbar.Controls.Add(MakeSecondaryButton("Copy list", (_, _) => CopyShoppingList()));
        shoppingToolbar.Controls.Add(MakeSecondaryButton("Export CSV", (_, _) => ExportShoppingCsv()));
        shoppingToolbar.Controls.Add(MakeSecondaryButton("Print list", (_, _) => PrintShoppingList()));
        var clearShoppingButton = MakeSecondaryButton("Clear all", (_, _) => ClearShoppingList());
        clearShoppingButton.ForeColor = Theme.Danger;
        shoppingToolbar.Controls.Add(clearShoppingButton);
        shoppingPage.Controls.Add(shoppingCards);
        shoppingPage.Controls.Add(shoppingToolbar);

        var historyToolbar = MakePageToolbar();
        var exportHistoryButton = MakeSecondaryButton("Export history CSV", (_, _) => ExportHistoryCsv());
        exportHistoryButton.Margin = new Padding(0, 0, 8, 8);
        var printHistoryButton = MakeSecondaryButton("Print history", (_, _) => PrintHistory());
        printHistoryButton.Margin = new Padding(0, 0, 8, 0);
        var historyLayout = new TableLayoutPanel
        {
            ColumnCount = 2,
            RowCount = 2,
            AutoSize = true,
            AutoSizeMode = AutoSizeMode.GrowAndShrink,
            Margin = Padding.Empty,
            Padding = Padding.Empty,
            BackColor = ink
        };
        historyLayout.ColumnStyles.Add(new ColumnStyle(SizeType.AutoSize));
        historyLayout.ColumnStyles.Add(new ColumnStyle(SizeType.AutoSize));
        historyLayout.RowStyles.Add(new RowStyle(SizeType.AutoSize));
        historyLayout.RowStyles.Add(new RowStyle(SizeType.AutoSize));
        historyLayout.Controls.Add(exportHistoryButton, 0, 0);
        historyLayout.Controls.Add(new Label
        {
            Text = "Exports the latest 500 recorded events to a CSV file you choose.",
            ForeColor = muted,
            Font = Theme.RowDetailFont,
            AutoSize = true,
            MaximumSize = new Size(430, 0),
            UseMnemonic = false,
            Margin = new Padding(0, 8, 0, 8)
        }, 1, 0);
        historyLayout.Controls.Add(printHistoryButton, 0, 1);
        historyLayout.Controls.Add(new Label
        {
            Text = "Stored inside this EXE with the inventory; keeps the latest 500 events.",
            ForeColor = muted,
            Font = Theme.RowDetailFont,
            AutoSize = true,
            MaximumSize = new Size(430, 0),
            UseMnemonic = false,
            Margin = new Padding(0, 8, 0, 0)
        }, 1, 1);
        historyToolbar.Controls.Add(historyLayout);
        historyPage.Controls.Add(historyCards);
        historyPage.Controls.Add(historyToolbar);

        var backupSyncToolbar = MakePageToolbar();
        backupSyncToolbar.Controls.Add(MakeSecondaryButton("Google Drive Sync", (_, _) => OpenGoogleDriveSync()));
        backupSyncToolbar.Controls.Add(MakeSecondaryButton("Backups", (_, _) => OpenBackups()));
        backupSyncToolbar.Controls.Add(MakeSecondaryButton("Import Backup", (_, _) => ImportBackupFile()));
        backupSyncToolbar.Controls.Add(MakeSecondaryButton("Export Backup", (_, _) => ExportBackupFile()));
        backupSyncPage.Controls.Add(backupSyncCards);
        backupSyncPage.Controls.Add(backupSyncToolbar);

        aboutPage.Controls.Add(BuildAboutPage());

        // Everything above was authored at 96 DPI; scale the whole shell once
        // so geometry matches the DPI-aware fonts and update derived positions.
        DpiLayout.ScaleTree(shell, uiScale);
        LayoutSidebar();
        UpdateNavigation();
        FitTabs();
        LayoutAboutPage();
        UpdateUndoButton();
    }

    // Keeps all sidebar destinations reachable on short windows: the brand
    // block and privacy note tighten before the nav list is allowed to scroll.
    private void LayoutSidebar()
    {
        if (sidebarPanel is null || sidebarLayout is null || sidebarMenu is null ||
            sidebarBrandMark is null || sidebarBrandName is null || sidebarBrandTag is null) return;
        var height = sidebarPanel.ClientSize.Height;
        if (height <= 0 || sidebarLayout.RowStyles.Count < 3) return;

        var menuNeed = sidebarMenu.Padding.Vertical + S(4);
        foreach (Control control in sidebarMenu.Controls)
            menuNeed += control.Height + control.Margin.Vertical;

        var fullBrand = S(196);
        var fullPrivacy = S(118);
        var compactBrand = S(108);
        var compactPrivacy = S(72);
        var compact = height < fullBrand + fullPrivacy + menuNeed;
        var brandRow = compact ? compactBrand : fullBrand;
        var privacyRow = compact ? compactPrivacy : fullPrivacy;
        var overflow = brandRow + privacyRow + menuNeed - height;

        if (compact)
        {
            var logo = S(56);
            sidebarBrandMark.SetBounds((S(280) - logo) / 2, S(3), logo, logo);
            sidebarBrandName.SetBounds(0, S(61), S(280), S(20));
            sidebarBrandTag.SetBounds(0, S(82), S(280), S(14));
        }
        else
        {
            sidebarBrandMark.SetBounds(S(76), S(14), S(128), S(128));
            sidebarBrandName.SetBounds(0, S(148), S(280), S(24));
            sidebarBrandTag.SetBounds(0, S(174), S(280), S(14));
        }

        sidebarLayout.RowStyles[0].Height = brandRow;
        sidebarLayout.RowStyles[2].Height = privacyRow;
        sidebarLayout.PerformLayout();

        var scroll = overflow > 0;
        if (sidebarMenu.AutoScroll != scroll)
        {
            sidebarMenu.AutoScroll = scroll;
            sidebarMenu.PerformLayout();
        }
    }

    private Button MakePrimaryButton(string text, EventHandler click)
    {
        var button = Theme.MakePrimaryButton(text, click);
        button.AutoSize = true;
        button.AutoSizeMode = AutoSizeMode.GrowAndShrink;
        button.MinimumSize = new Size(180, 42);
        button.Padding = new Padding(14, 0, 14, 0);
        button.Margin = new Padding(0, 0, 8, 0);
        button.AccessibleName = CleanButtonText(text);
        AddFocusCue(button);
        return button;
    }

    private Button MakeSecondaryButton(string text, EventHandler click)
    {
        var button = new Button
        {
            Text = text, AutoSize = true, AutoSizeMode = AutoSizeMode.GrowAndShrink,
            FlatStyle = FlatStyle.Flat,
            BackColor = panelRaised, ForeColor = this.text, Font = Theme.ButtonFont,
            Margin = new Padding(0, 0, 8, 0), Cursor = Cursors.Hand,
            Padding = new Padding(12, 8, 12, 8), UseMnemonic = false,
            UseVisualStyleBackColor = false, AccessibleName = CleanButtonText(text)
        };
        button.FlatAppearance.BorderColor = line;
        button.FlatAppearance.BorderSize = 1;
        button.FlatAppearance.MouseOverBackColor = Theme.Hover;
        button.FlatAppearance.MouseDownBackColor = Theme.Pressed;
        AddFocusCue(button);
        button.Click += click;
        return button;
    }

    // Wrapping action row used at the top of the Filament, Nozzles, Overview,
    // Shopping, History and Backups & File Sync pages. It grows downwards when the window is narrow.
    private FlowLayoutPanel MakePageToolbar() => new()
    {
        Dock = DockStyle.Top,
        AutoSize = true,
        AutoSizeMode = AutoSizeMode.GrowAndShrink,
        WrapContents = true,
        FlowDirection = FlowDirection.LeftToRight,
        Padding = new Padding(25, 8, 17, 0),
        Margin = Padding.Empty,
        BackColor = ink
    };

    internal static string CleanButtonText(string text) =>
        text.Replace("＋", "").Trim();

    internal static void AddFocusCue(Control control)
    {
        var showFocusCues = typeof(Control).GetProperty("ShowFocusCues", System.Reflection.BindingFlags.Instance | System.Reflection.BindingFlags.NonPublic);
        control.Enter += (_, _) => control.Invalidate();
        control.Leave += (_, _) => control.Invalidate();
        control.Paint += (_, e) =>
        {
            if (!control.Focused) return;
            if (showFocusCues?.GetValue(control) is bool show && !show) return;
            var rect = control.ClientRectangle;
            rect.Inflate(-2, -2);
            ControlPaint.DrawFocusRectangle(e.Graphics, rect, control.ForeColor, control.BackColor);
        };
    }

    private void UpdateFilterBar()
    {
        var page = mainTabs.SelectedTab;
        var showFilterBar = page != historyPage && page != backupSyncPage && page != aboutPage;
        filterHost.Visible = showFilterBar;
        if (filterRowStyle is not null) filterRowStyle.Height = showFilterBar ? S(52) : 0;
        var showStockFilter = page != shoppingPage;
        viewLabel.Visible = showStockFilter;
        viewCombo.Visible = showStockFilter;
        filterHost.Parent?.PerformLayout();
    }

    private void SetupCards(Panel cards)
    {
        cards.Dock = DockStyle.Fill;
        cards.AutoScroll = true;
        // Keep the final row clear of the app's bottom status bar when scrolling.
        cards.Padding = new Padding(25, 10, 25, 56);
        cards.BackColor = ink;
        Theme.EnableDarkTheme(cards);
        // ClientSize (not Size) changes when a scrollbar appears; refit the rows
        // so a vertical bar never triggers a horizontal one.
        cards.ClientSizeChanged += (_, _) => ResizeListRows(cards);
        typeof(Control).GetProperty("DoubleBuffered", System.Reflection.BindingFlags.Instance | System.Reflection.BindingFlags.NonPublic)
            ?.SetValue(cards, true);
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
        undoButton.ForeColor = canUndo ? text : Theme.Disabled;
        tooltips.SetToolTip(undoButton, canUndo
            ? $"Undo {undoStack[undoStack.Count - 1].Label} (Ctrl+Z)"
            : "Undo last inventory change (Ctrl+Z)");
    }

    private bool CommitWithUndo(string label, Action mutation)
    {
        PushUndo(label);
        mutation();
        if (!SaveDataOnly())
        {
            data = EmbeddedStore.Clone(undoStack[undoStack.Count - 1].Data);
            undoStack.RemoveAt(undoStack.Count - 1);
            UpdateUndoButton();
            RefreshViews();
            return false;
        }
        UpdateUndoButton();
        return true;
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

    private bool SaveDataOnly()
    {
        try
        {
            var result = EmbeddedStore.SaveIfUnchanged(data, currentGeneration);
            if (result.Conflict)
            {
                var choice = MessageBox.Show(this,
                    "Another copy of Nias Workshop saved newer inventory while this window was open.\n\n" +
                    "Yes = reload the newer inventory and discard this window’s unsaved change\n" +
                    "No = overwrite the newer inventory with this window\n" +
                    "Cancel = keep editing without saving",
                    "Inventory changed on disk", MessageBoxButtons.YesNoCancel, MessageBoxIcon.Warning,
                    MessageBoxDefaultButton.Button3);
                if (choice == DialogResult.Cancel) return false;
                if (choice == DialogResult.Yes)
                {
                    var latest = EmbeddedStore.LoadWithStatus();
                    data = latest.Data;
                    currentGeneration = latest.Generation;
                    undoStack.Clear();
                    UpdateUndoButton();
                    RefreshViews();
                    UpdateStatus("●  RELOADED NEWER INVENTORY FROM DISK");
                    return true;
                }
                result = new EmbeddedStore.SaveResult { Generation = EmbeddedStore.Save(data) };
            }
            currentGeneration = result.Generation;
            lastLocalChangeUtc = DateTimeOffset.UtcNow;
            InventoryMemory.SaveRemembered(data, currentGeneration);
            UpdateStatus("●  SAVED WITH THIS APP");
            if (!suppressGoogleDriveAutoPush) ScheduleGoogleDriveAutoPush();
            return true;
        }
        catch (Exception ex)
        {
            MessageBox.Show(this, "Could not save inventory inside the EXE.\n\nUse a writable NTFS drive and ensure the EXE is not blocked by permissions.\n\n" + ex.Message,
                "Save failed", MessageBoxButtons.OK, MessageBoxIcon.Error);
            return false;
        }
    }

    private void UpdateStatus(string prefix = "●  INVENTORY SAVED WITH THIS APP")
    {
        status.ForeColor = muted;
        var parts = new List<string> { prefix };
        var lowStock = data.Spools.Count(IsLowStock) + data.ResinBottles.Count(IsLowStock) + data.Nozzles.Count(IsLowStock);
        if (lowStock > 0) parts.Add("LOW STOCK: " + lowStock);
        parts.Add("TOTAL VALUE: " + InventoryOperations.CalculateInventoryValue(data).ToString("0.00", System.Globalization.CultureInfo.CurrentCulture));
        status.Text = string.Join("  ·  ", parts);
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
            if (!searchBox.Visible) mainTabs.SelectedTab = filamentPage;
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
        if (keyData == (Keys.Control | Keys.D2)) { mainTabs.SelectedTab = resinPage; return true; }
        if (keyData == (Keys.Control | Keys.D3)) { mainTabs.SelectedTab = nozzlePage; return true; }
        if (keyData == (Keys.Control | Keys.D4)) { mainTabs.SelectedTab = overviewPage; return true; }
        if (keyData == (Keys.Control | Keys.D5)) { mainTabs.SelectedTab = shoppingPage; return true; }
        if (keyData == (Keys.Control | Keys.D6)) { mainTabs.SelectedTab = historyPage; return true; }
        if (keyData == (Keys.Control | Keys.D7)) { mainTabs.SelectedTab = backupSyncPage; return true; }
        if (keyData == (Keys.Control | Keys.D8)) { mainTabs.SelectedTab = aboutPage; return true; }
        return base.ProcessCmdKey(ref msg, keyData);
    }
}
