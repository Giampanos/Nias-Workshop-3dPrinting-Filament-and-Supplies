using System;
using System.Collections.Generic;
using System.Drawing;
using System.Linq;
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
    private readonly ComboBox sortCombo = new();
    private readonly ComboBox viewCombo = new();
    private readonly Label viewLabel = new();
    private readonly FlowLayoutPanel filterBar = new();
    private readonly Panel topArea = new();
    private readonly System.Windows.Forms.Timer searchTimer = new() { Interval = 180 };
    private readonly System.Windows.Forms.Timer placementTimer = new() { Interval = 700 };
    private readonly Panel contentHost = new();
    private readonly TabPage overviewPage = new("Overview");
    private readonly TabPage filamentPage = new("Filament");
    private readonly TabPage nozzlePage = new("Nozzles");
    private readonly TabPage shoppingPage = new("Shopping list");
    private readonly TabPage historyPage = new("History");
    private readonly FlowLayoutPanel filamentCards = new();
    private readonly FlowLayoutPanel nozzleCards = new();
    private readonly FlowLayoutPanel overviewList = new();
    private readonly FlowLayoutPanel shoppingCards = new();
    private readonly FlowLayoutPanel historyCards = new();
    private readonly Label status = new();
    private bool synchronizingQuantities;
    private bool applyingViewState;
    private long currentGeneration;
    private DateTime? lastBackupExportUtc;
    private long lastBackupExportGeneration;
    private string? storageIssue;
    private float uiScale = 1f;
    private int lastDeviceDpi = 96;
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
    private readonly Font fontEyebrow = new("Segoe UI", 7.5f, FontStyle.Bold);
    private readonly Font fontRowTitle = new("Segoe UI", 9, FontStyle.Bold);
    private readonly Font fontRowDetail = new("Segoe UI", 8.5f);
    private readonly Font fontRowQuantity = new("Segoe UI", 9);
    private readonly Font fontRowButton = new("Segoe UI", 8);
    private readonly Font fontSection = new("Segoe UI", 9, FontStyle.Bold);
    private readonly Font fontEmpty = new("Segoe UI", 9);
    private readonly Font fontTabActive = new("Segoe UI", 9, FontStyle.Bold);
    private readonly Font fontTabInactive = new("Segoe UI", 9, FontStyle.Regular);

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
        var remembered = InventoryMemory.Load();
        lastBackupExportUtc = remembered?.LastBackupExportUtc;
        lastBackupExportGeneration = remembered?.LastBackupExportGeneration ?? 0;
        storageIssue = StorageChecks.DescribeIssue(Application.ExecutablePath);
        settings = SettingsStore.LoadLowStock();
        Text = "Nias Workshop 3D Printing Filament & Supplies";
        Icon = Icon.ExtractAssociatedIcon(Application.ExecutablePath) ?? SystemIcons.Application;
        MinimumSize = new Size(900, 600);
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
        Font = new Font("Segoe UI", 9.5f);
        ForeColor = text;
        DoubleBuffered = true;
        BuildUi();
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
            if (!skipUpdateCheck) StartStartupUpdateCheck();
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
        ResizeListRows(filamentCards);
        ResizeListRows(nozzleCards);
        ResizeListRows(overviewList);
        ResizeListRows(shoppingCards);
        ResizeListRows(historyCards);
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
        var summary = $"{newest.Data.Spools.Count} filament, {newest.Data.Nozzles.Count} nozzle and {newest.Data.ShoppingList.Count} shopping entr{(newest.Data.ShoppingList.Count == 1 ? "y" : "ies")}";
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
        page == nozzlePage ? "nozzles" :
        page == overviewPage ? "overview" :
        page == shoppingPage ? "shopping" :
        page == historyPage ? "history" : "filament";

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

    private int InventoryItemCount => data.Spools.Count + data.Nozzles.Count + data.ShoppingList.Count;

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
        foreach (var page in new[] { filamentPage, nozzlePage, overviewPage, shoppingPage, historyPage })
        {
            page.BackColor = ink;
            page.ForeColor = text;
            mainTabs.TabPages.Add(page);
        }
        mainTabs.SelectedIndex = 0;
        contentHost.Controls.Add(mainTabs);
        var navigation = new Panel { Dock = DockStyle.Top, Height = 50, BackColor = ink, Padding = new Padding(12, 4, 12, 4) };
        var primaryNavigation = new FlowLayoutPanel { Dock = DockStyle.Left, Width = 660, BackColor = ink, WrapContents = false };
        var filamentTabButton = MakeTabButton("Filament", filamentPage);
        var nozzleTabButton = MakeTabButton("Nozzles", nozzlePage);
        var overviewTabButton = MakeTabButton("Overview", overviewPage);
        var historyTabButton = MakeTabButton("History", historyPage);
        primaryNavigation.Controls.AddRange([filamentTabButton, nozzleTabButton, overviewTabButton, historyTabButton]);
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

        filterBar.Dock = DockStyle.Bottom;
        filterBar.Height = 46;
        filterBar.Padding = new Padding(16, 4, 8, 2);
        filterBar.BackColor = ink;
        filterBar.WrapContents = false;
        var searchLabel = new Label { Text = "Search", ForeColor = muted, Font = fontRowDetail, AutoSize = true, Margin = new Padding(4, 13, 2, 0) };
        searchBox.Width = 190;
        searchBox.Margin = new Padding(0, 9, 12, 0);
        searchBox.BackColor = panelRaised;
        searchBox.ForeColor = text;
        searchBox.BorderStyle = BorderStyle.FixedSingle;
        searchBox.Font = fontRowQuantity;
        searchBox.AccessibleName = "Search inventory and shopping list";
        var sortLabel = new Label { Text = "Sort", ForeColor = muted, Font = fontRowDetail, AutoSize = true, Margin = new Padding(4, 13, 2, 0) };
        sortCombo.DropDownStyle = ComboBoxStyle.DropDownList;
        sortCombo.Width = 160;
        sortCombo.Margin = new Padding(0, 7, 12, 0);
        sortCombo.BackColor = panelRaised;
        sortCombo.ForeColor = text;
        sortCombo.FlatStyle = FlatStyle.Flat;
        sortCombo.Font = fontRowQuantity;
        sortCombo.AccessibleName = "Sort items";
        sortCombo.Items.AddRange(new object[] { "Brand (A–Z)", "Type (A–Z)", "Quantity (high–low)", "Quantity (low–high)", "Recently added" });
        sortCombo.SelectedIndex = 0;
        viewLabel.Text = "Show";
        viewLabel.ForeColor = muted;
        viewLabel.Font = fontRowDetail;
        viewLabel.AutoSize = true;
        viewLabel.Margin = new Padding(4, 13, 2, 0);
        viewCombo.DropDownStyle = ComboBoxStyle.DropDownList;
        viewCombo.Width = 160;
        viewCombo.Margin = new Padding(0, 7, 12, 0);
        viewCombo.BackColor = panelRaised;
        viewCombo.ForeColor = text;
        viewCombo.FlatStyle = FlatStyle.Flat;
        viewCombo.Font = fontRowQuantity;
        viewCombo.AccessibleName = "Show stock filter";
        viewCombo.Items.AddRange(new object[] { "In stock", "Empty / used up", "All items" });
        viewCombo.SelectedIndex = 0;
        filterBar.Controls.AddRange(new Control[] { searchLabel, searchBox, sortLabel, sortCombo, viewLabel, viewCombo });
        searchBox.TextChanged += (_, _) => { searchTimer.Stop(); searchTimer.Start(); };
        searchTimer.Tick += (_, _) => { searchTimer.Stop(); RefreshViews(); };
        sortCombo.SelectedIndexChanged += (_, _) => { if (sortCombo.SelectedIndex >= 0) RefreshViews(); };
        viewCombo.SelectedIndexChanged += (_, _) => { if (viewCombo.SelectedIndex >= 0) RefreshViews(); };

        topArea.Dock = DockStyle.Top;
        topArea.Height = 96;
        topArea.BackColor = ink;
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
                (historyTabButton, historyPage),
                (shoppingTabButton, shoppingPage)
            })
            {
                var active = mainTabs.SelectedTab == page;
                button.BackColor = active ? text : panelRaised;
                button.ForeColor = active ? ink : muted;
                button.Font = active ? fontTabActive : fontTabInactive;
            }
            UpdateFilterBar();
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
        SetupCards(historyCards);
        historyCards.FlowDirection = FlowDirection.TopDown;
        historyCards.WrapContents = false;
        historyCards.SizeChanged += (_, _) => ResizeListRows(historyCards);

        var filamentToolbar = new FlowLayoutPanel { Dock = DockStyle.Top, Height = 58, Padding = new Padding(16, 10, 8, 4), BackColor = ink };
        filamentToolbar.Controls.Add(MakeButton("＋  Add filament", (_, _) => AddSpool()));
        filamentPage.Controls.Add(filamentCards);
        filamentPage.Controls.Add(filamentToolbar);
        var nozzleToolbar = new FlowLayoutPanel { Dock = DockStyle.Top, Height = 58, Padding = new Padding(16, 10, 8, 4), BackColor = ink };
        nozzleToolbar.Controls.Add(MakeButton("＋  Add nozzle", (_, _) => AddNozzle()));
        nozzlePage.Controls.Add(nozzleCards);
        nozzlePage.Controls.Add(nozzleToolbar);

        var overviewToolbar = new FlowLayoutPanel
        {
            Dock = DockStyle.Top,
            Height = 148,
            WrapContents = true,
            Padding = new Padding(16, 10, 8, 4),
            BackColor = ink
        };
        overviewToolbar.Controls.Add(MakeButton("Export list", (_, _) => ExportOverviewList()));
        overviewToolbar.Controls.Add(MakeButton("Export CSV", (_, _) => ExportOverviewCsv()));
        overviewToolbar.Controls.Add(MakeSecondaryButton("Import CSV…", (_, _) => ImportCsvFile()));
        overviewToolbar.Controls.Add(MakeSecondaryButton("CSV template…", (_, _) => ExportCsvTemplate()));
        overviewToolbar.Controls.Add(MakeSecondaryButton("Print list", (_, _) => PrintInventoryList()));
        overviewToolbar.Controls.Add(MakeSecondaryButton("Print labels", (_, _) => PrintSpoolLabels()));
        overviewToolbar.Controls.Add(MakeSecondaryButton("Backups…", (_, _) => OpenBackups()));
        overviewToolbar.Controls.Add(MakeSecondaryButton("Export backup…", (_, _) => ExportBackupFile()));
        overviewToolbar.Controls.Add(MakeSecondaryButton("Import backup…", (_, _) => ImportBackupFile()));
        overviewToolbar.Controls.Add(MakeSecondaryButton("Add low-stock to list", (_, _) => AddLowStockToShoppingList()));
        overviewToolbar.Controls.Add(MakeSecondaryButton("Settings…", (_, _) => OpenSettings()));
        overviewToolbar.Controls.Add(MakeSecondaryButton("About", (_, _) => OpenAbout()));
        overviewPage.Controls.Add(overviewList);
        overviewPage.Controls.Add(overviewToolbar);

        var shoppingToolbar = new FlowLayoutPanel { Dock = DockStyle.Top, Height = 58, Padding = new Padding(16, 10, 8, 4), BackColor = ink };
        shoppingToolbar.Controls.Add(MakeButton("＋  Add shopping item", (_, _) => AddShoppingItem()));
        shoppingToolbar.Controls.Add(MakeSecondaryButton("Copy list", (_, _) => CopyShoppingList()));
        shoppingToolbar.Controls.Add(MakeSecondaryButton("Export CSV", (_, _) => ExportShoppingCsv()));
        shoppingToolbar.Controls.Add(MakeSecondaryButton("Print list", (_, _) => PrintShoppingList()));
        var clearShoppingButton = MakeSecondaryButton("Clear all", (_, _) => ClearShoppingList());
        clearShoppingButton.ForeColor = Theme.Danger;
        shoppingToolbar.Controls.Add(clearShoppingButton);
        shoppingPage.Controls.Add(shoppingCards);
        shoppingPage.Controls.Add(shoppingToolbar);

        var historyToolbar = new FlowLayoutPanel { Dock = DockStyle.Top, Height = 92, Padding = new Padding(16, 10, 8, 4), BackColor = ink, WrapContents = true };
        historyToolbar.Controls.Add(MakeSecondaryButton("Export history CSV", (_, _) => ExportHistoryCsv()));
        historyToolbar.Controls.Add(MakeSecondaryButton("Print history", (_, _) => PrintHistory()));
        historyToolbar.Controls.Add(new Label
        {
            Text = "Usage history is stored inside this EXE with the inventory and keeps the latest 500 events.",
            ForeColor = muted,
            Font = fontRowDetail,
            AutoSize = true,
            Margin = new Padding(4, 12, 0, 0)
        });
        historyPage.Controls.Add(historyCards);
        historyPage.Controls.Add(historyToolbar);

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
        button.AccessibleName = CleanButtonText(text);
        AddFocusCue(button);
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
            Font = fontTabInactive,
            Margin = new Padding(3, 0, 5, 0),
            Cursor = Cursors.Hand,
            AccessibleName = text + " tab"
        };
        button.FlatAppearance.BorderColor = line;
        button.FlatAppearance.MouseOverBackColor = Theme.Hover;
        AddFocusCue(button);
        MakeRounded(button, 12);
        button.Click += (_, _) => mainTabs.SelectedTab = page;
        return button;
    }

    private Button MakeSecondaryButton(string text, EventHandler click)
    {
        var button = new Button { Text = text, AutoSize = true, Height = 40, FlatStyle = FlatStyle.Flat, BackColor = panelRaised, ForeColor = this.text, Font = new Font("Segoe UI", 9, FontStyle.Regular), Margin = new Padding(4, 2, 8, 2), Cursor = Cursors.Hand, Padding = new Padding(12, 0, 12, 0) };
        button.FlatAppearance.BorderColor = line;
        button.FlatAppearance.MouseOverBackColor = Theme.Hover;
        button.AccessibleName = CleanButtonText(text);
        AddFocusCue(button);
        MakeRounded(button, 18);
        button.Click += click;
        return button;
    }

    internal static string CleanButtonText(string text) =>
        text.Replace("＋", "").Trim();

    internal static void AddFocusCue(Control control)
    {
        control.Enter += (_, _) => control.Invalidate();
        control.Leave += (_, _) => control.Invalidate();
        control.Paint += (_, e) =>
        {
            if (!control.Focused) return;
            var rect = control.ClientRectangle;
            rect.Inflate(-2, -2);
            ControlPaint.DrawFocusRectangle(e.Graphics, rect, control.ForeColor, control.BackColor);
        };
    }

    private void UpdateFilterBar()
    {
        var page = mainTabs.SelectedTab;
        var showFilterBar = page != historyPage;
        filterBar.Visible = showFilterBar;
        var showStockFilter = page != shoppingPage;
        viewLabel.Visible = showStockFilter;
        viewCombo.Visible = showStockFilter;
        topArea.Height = showFilterBar ? 96 : 50;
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
            InventoryMemory.SaveRemembered(data, currentGeneration);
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

    private void UpdateStatus(string prefix = "●  INVENTORY SAVED WITH THIS APP")
    {
        var parts = new List<string> { prefix };
        var lowStock = data.Spools.Count(IsLowStock) + data.Nozzles.Count(IsLowStock);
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
        if (keyData == (Keys.Control | Keys.D2)) { mainTabs.SelectedTab = nozzlePage; return true; }
        if (keyData == (Keys.Control | Keys.D3)) { mainTabs.SelectedTab = overviewPage; return true; }
        if (keyData == (Keys.Control | Keys.D4)) { mainTabs.SelectedTab = shoppingPage; return true; }
        if (keyData == (Keys.Control | Keys.D5)) { mainTabs.SelectedTab = historyPage; return true; }
        return base.ProcessCmdKey(ref msg, keyData);
    }
}
