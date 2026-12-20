using System;
using System.Collections.Generic;
using System.Drawing;
using System.Linq;
using System.Windows.Forms;

namespace NiasWorkshop;

internal sealed class SpoolEditForm : Form
{
    private sealed class SpoolRow
    {
        public Panel Panel { get; set; } = new();
        public Label Label { get; set; } = new();
        public Label GramsLabel { get; set; } = new();
        public NumericUpDown Grams { get; set; } = new();
        public Button RemoveButton { get; set; } = new();
    }

    private readonly Color ink = Theme.Ink;
    private readonly Color panelColor = Theme.Panel;
    private readonly Color raised = Theme.Raised;
    private readonly Color lineColor = Theme.Line;
    private readonly Color textColor = Theme.Text;
    private readonly Color mutedColor = Theme.Muted;
    private readonly float uiScale;

    private readonly Theme.DarkComboBox brandCombo = new();
    private readonly Theme.DarkComboBox typeCombo = new();
    private readonly Theme.DarkComboBox colorCombo = new();
    private readonly Theme.DarkComboBox diameterCombo = new();
    private readonly NumericUpDown weightInput = new();
    private readonly NumericUpDown priceInput = new();
    private readonly TextBox notesInput = new();
    private readonly Panel spoolList = new();
    private readonly Label emptyLabel = new();
    private readonly List<SpoolRow> spoolRows = new();

    private int S(int value) => Math.Max(1, (int)Math.Round(value * uiScale));

    public SpoolEditForm(Spool? existing)
    {
        uiScale = DpiLayout.SystemScale();
        Text = existing is null ? "Add filament to inventory" : "Edit filament";
        Width = 540;
        Height = 700;
        MinimumSize = new Size(500, 590);
        StartPosition = FormStartPosition.CenterParent;
        FormBorderStyle = FormBorderStyle.FixedDialog;
        MinimizeBox = false;
        MaximizeBox = false;
        AutoScaleMode = AutoScaleMode.Dpi;
        BackColor = ink;
        ForeColor = textColor;
        Font = Theme.BodyFont;
        WindowAppearance.Attach(this);

        var root = new TableLayoutPanel
        {
            Dock = DockStyle.Fill,
            ColumnCount = 1,
            RowCount = 3,
            BackColor = ink,
            Margin = Padding.Empty,
            Padding = Padding.Empty
        };
        root.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 100));
        root.RowStyles.Add(new RowStyle(SizeType.Absolute, 306));
        root.RowStyles.Add(new RowStyle(SizeType.Percent, 100));
        root.RowStyles.Add(new RowStyle(SizeType.Absolute, 56));

        var fieldsTable = new TableLayoutPanel
        {
            Dock = DockStyle.Fill,
            ColumnCount = 2,
            BackColor = ink,
            Padding = new Padding(16, 8, 16, 4),
            Margin = Padding.Empty
        };
        fieldsTable.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 40));
        fieldsTable.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 60));

        var selectedBrand = existing?.Brand ?? "Other";
        var brandOptions = ReferenceCatalog.FilamentBrands.ToList();
        if (!string.IsNullOrWhiteSpace(selectedBrand) && !brandOptions.Contains(selectedBrand, StringComparer.OrdinalIgnoreCase))
            brandOptions.Add(selectedBrand);
        ConfigureCombo(brandCombo, brandOptions, selectedBrand, "Filament brand");

        var typeOptions = ReferenceCatalog.TypesForBrand(selectedBrand).ToList();
        var selectedType = existing?.Type ?? ReferenceCatalog.DefaultTypeForBrand(selectedBrand);
        if (!string.IsNullOrWhiteSpace(selectedType) && !typeOptions.Contains(selectedType, StringComparer.OrdinalIgnoreCase))
            typeOptions.Add(selectedType);
        ConfigureCombo(typeCombo, typeOptions, selectedType, "Filament type");

        var colorOptions = ReferenceCatalog.ColorsForBrand(selectedBrand).ToList();
        var selectedColor = existing?.Color ?? "Black";
        if (!string.IsNullOrWhiteSpace(selectedColor) && !colorOptions.Contains(selectedColor, StringComparer.OrdinalIgnoreCase))
            colorOptions.Add(selectedColor);
        ConfigureCombo(colorCombo, colorOptions, selectedColor, "Filament color");

        ConfigureCombo(diameterCombo, ["1.75 mm", "2.85 mm", "3.00 mm"], existing?.Diameter ?? "1.75 mm", "Filament diameter");

        ConfigureNumber(weightInput, existing?.SpoolWeightGrams ?? 1000, 1, 100000);
        weightInput.AccessibleName = "Spool weight in grams";
        ConfigureMoney(priceInput, existing?.PricePerSpool ?? 0m, 0m, 1000000m);
        priceInput.AccessibleName = "Price per spool";
        notesInput.Multiline = true;
        notesInput.ScrollBars = ScrollBars.Vertical;
        notesInput.Dock = DockStyle.Fill;
        notesInput.BackColor = raised;
        notesInput.ForeColor = textColor;
        notesInput.BorderStyle = BorderStyle.FixedSingle;
        notesInput.Font = Theme.BodyFont;
        notesInput.Text = existing?.Notes ?? "";
        notesInput.AccessibleName = "Notes";
        Theme.EnableDarkTheme(notesInput);

        AddField(fieldsTable, 0, "Brand", brandCombo, 38);
        AddField(fieldsTable, 1, "Filament type", typeCombo, 38);
        AddField(fieldsTable, 2, "Color", colorCombo, 38);
        AddField(fieldsTable, 3, "Filament diameter", diameterCombo, 38);
        AddField(fieldsTable, 4, "Spool weight (grams)", weightInput, 38);
        AddField(fieldsTable, 5, "Price per spool", priceInput, 38);
        AddField(fieldsTable, 6, "Notes", notesInput, 58);

        brandCombo.TextChanged += (_, _) =>
        {
            // Avoid rebuilding the type and color lists while nothing changed.
            if (!ReferenceCatalog.FilamentBrands.Contains(brandCombo.Text, StringComparer.OrdinalIgnoreCase) &&
                !string.Equals(brandCombo.Text, "Other", StringComparison.OrdinalIgnoreCase)) return;
            var availableTypes = ReferenceCatalog.TypesForBrand(brandCombo.Text);
            var keepType = availableTypes.Contains(typeCombo.Text, StringComparer.OrdinalIgnoreCase)
                ? typeCombo.Text
                : ReferenceCatalog.DefaultTypeForBrand(brandCombo.Text);
            typeCombo.BeginUpdate();
            typeCombo.Items.Clear();
            typeCombo.Items.AddRange(availableTypes.Cast<object>().ToArray());
            typeCombo.SelectedItem = availableTypes.Cast<object>().FirstOrDefault(item =>
                string.Equals(item.ToString(), keepType, StringComparison.OrdinalIgnoreCase)) ?? typeCombo.Items[0];
            Theme.ClearSelection(typeCombo);
            typeCombo.EndUpdate();

            var availableColors = ReferenceCatalog.ColorsForBrand(brandCombo.Text);
            var keepColor = availableColors.Contains(colorCombo.Text, StringComparer.OrdinalIgnoreCase)
                ? colorCombo.Text
                : availableColors[0];
            colorCombo.BeginUpdate();
            colorCombo.Items.Clear();
            colorCombo.Items.AddRange(availableColors.Cast<object>().ToArray());
            colorCombo.SelectedItem = availableColors.Cast<object>().FirstOrDefault(item =>
                string.Equals(item.ToString(), keepColor, StringComparison.OrdinalIgnoreCase)) ?? colorCombo.Items[0];
            Theme.ClearSelection(colorCombo);
            colorCombo.EndUpdate();
        };

        var spoolPanel = new Panel
        {
            Dock = DockStyle.Fill,
            BackColor = panelColor,
            Padding = new Padding(16, 8, 16, 10),
            Margin = new Padding(0, 4, 0, 4)
        };
        var spoolHeader = new Panel
        {
            Dock = DockStyle.Top,
            Height = 62,
            BackColor = panelColor
        };
        var spoolTitle = new Label
        {
            Text = "SPOOLS  ·  REMAINING GRAMS",
            Location = new Point(0, 2),
            Size = new Size(480, 18),
            ForeColor = Theme.Accent,
            BackColor = panelColor,
            Font = Theme.SmallSemiboldFont,
            TextAlign = ContentAlignment.MiddleLeft,
            UseMnemonic = false
        };
        var spoolHint = new Label
        {
            Text = "Each row is one physical spool and is edited separately. The open spool is the one with the lowest remaining grams.",
            Location = new Point(0, 22),
            Size = new Size(468, 36),
            ForeColor = mutedColor,
            BackColor = panelColor,
            Font = Theme.RowDetailFont,
            TextAlign = ContentAlignment.TopLeft,
            UseMnemonic = false
        };
        spoolHeader.Controls.AddRange([spoolTitle, spoolHint]);

        spoolList.Dock = DockStyle.Fill;
        spoolList.AutoScroll = true;
        spoolList.BackColor = panelColor;
        spoolList.Padding = new Padding(0, 2, 0, 2);
        spoolList.SizeChanged += (_, _) => ResizeSpoolRows();
        spoolList.ClientSizeChanged += (_, _) => ResizeSpoolRows();
        Theme.EnableDarkTheme(spoolList);

        emptyLabel.AutoSize = false;
        emptyLabel.Height = 34;
        emptyLabel.ForeColor = mutedColor;
        emptyLabel.BackColor = panelColor;
        emptyLabel.Font = Theme.RowDetailFont;
        emptyLabel.Text = "No spools. Use + Add full spool to add one.";
        emptyLabel.TextAlign = ContentAlignment.MiddleLeft;
        emptyLabel.UseMnemonic = false;
        emptyLabel.Margin = Padding.Empty;
        spoolList.Controls.Add(emptyLabel);

        spoolPanel.Controls.Add(spoolList);
        spoolPanel.Controls.Add(spoolHeader);

        var buttons = new FlowLayoutPanel
        {
            Dock = DockStyle.Fill,
            Height = 56,
            FlowDirection = FlowDirection.RightToLeft,
            Padding = new Padding(8, 10, 8, 10),
            BackColor = panelColor,
            Margin = Padding.Empty
        };
        buttons.Paint += (_, e) =>
        {
            using var pen = new Pen(lineColor);
            e.Graphics.DrawLine(pen, 0, 0, buttons.Width, 0);
        };
        var save = Theme.MakePrimaryButton("Save");
        save.AutoSize = false;
        save.DialogResult = DialogResult.OK;
        save.Size = new Size(100, 36);
        save.Margin = new Padding(8, 0, 0, 0);
        save.AccessibleName = "Save";
        MainForm.AddFocusCue(save);
        var cancel = Theme.MakeButton("Cancel", raised, textColor);
        cancel.AutoSize = false;
        cancel.DialogResult = DialogResult.Cancel;
        cancel.Size = new Size(90, 36);
        cancel.Margin = new Padding(8, 0, 0, 0);
        cancel.AccessibleName = "Cancel";
        MainForm.AddFocusCue(cancel);
        var addFullSpool = Theme.MakeButton("+  Add full spool", raised, textColor);
        addFullSpool.AutoSize = false;
        addFullSpool.Size = new Size(150, 36);
        addFullSpool.Margin = Padding.Empty;
        addFullSpool.AccessibleName = "Add full spool";
        MainForm.AddFocusCue(addFullSpool);
        addFullSpool.Click += (_, _) => AddSpoolRow((int)weightInput.Value);
        buttons.Controls.Add(save);
        buttons.Controls.Add(cancel);
        buttons.Controls.Add(addFullSpool);

        root.Controls.Add(fieldsTable, 0, 0);
        root.Controls.Add(spoolPanel, 0, 1);
        root.Controls.Add(buttons, 0, 2);
        Controls.Add(root);
        AcceptButton = save;
        CancelButton = cancel;

        weightInput.ValueChanged += (_, _) =>
        {
            foreach (var row in spoolRows)
            {
                row.Grams.Maximum = weightInput.Value;
                if (row.Grams.Value > weightInput.Value) row.Grams.Value = weightInput.Value;
            }
        };

        // Static chrome above is authored at 96 DPI. Scale it once, then add the
        // initial spool rows (each row is scaled as it is created).
        DpiLayout.ScaleTree(this, uiScale);

        if (existing is null)
        {
            AddSpoolRow((int)weightInput.Value);
        }
        else
        {
            var initialRemainings = existing.SpoolRemainings is { Count: > 0 }
                ? existing.SpoolRemainings.ToList()
                : Enumerable.Repeat(Math.Max(0, existing.RemainingGrams), Math.Max(0, existing.Quantity)).ToList();
            foreach (var grams in initialRemainings) AddSpoolRow(grams);
        }
        RelabelRows();
    }

    public string BrandValue => brandCombo.Text.Trim();
    public string TypeValue => typeCombo.Text.Trim();
    public string ColorValue => colorCombo.Text.Trim();
    public string DiameterValue => diameterCombo.Text.Trim();
    public string NotesValue => notesInput.Text.Trim();
    public int SpoolWeightGrams => (int)weightInput.Value;
    public decimal PricePerSpool => priceInput.Value;
    public List<int> SpoolRemainings => spoolRows.Select(row => (int)row.Grams.Value).ToList();

    private void ConfigureCombo(ComboBox combo, IEnumerable<string> values, string selected, string accessibleName)
    {
        var options = values.ToList();
        if (!string.IsNullOrWhiteSpace(selected) && !options.Contains(selected, StringComparer.OrdinalIgnoreCase))
            options.Add(selected);
        combo.DropDownStyle = ComboBoxStyle.DropDown;
        combo.Dock = DockStyle.Fill;
        combo.Items.AddRange(options.Cast<object>().ToArray());
        combo.SelectedItem = options.FirstOrDefault(option => string.Equals(option, selected, StringComparison.OrdinalIgnoreCase))
            ?? (combo.Items.Count > 0 ? combo.Items[0] : null);
        combo.AccessibleName = accessibleName;
    }

    private void ConfigureNumber(NumericUpDown control, int value, int min, int max)
    {
        control.Dock = DockStyle.Fill;
        control.Minimum = min;
        control.Maximum = max;
        control.Value = Math.Min(Math.Max(value, min), max);
        control.ThousandsSeparator = true;
        control.BackColor = raised;
        control.ForeColor = textColor;
        control.BorderStyle = BorderStyle.FixedSingle;
        control.Font = Theme.BodyFont;
        Theme.EnableDarkTheme(control);
    }

    private void ConfigureMoney(NumericUpDown control, decimal value, decimal min, decimal max)
    {
        control.Dock = DockStyle.Fill;
        control.DecimalPlaces = 2;
        control.Increment = 0.5m;
        control.Minimum = min;
        control.Maximum = max;
        control.Value = Math.Min(Math.Max(value, min), max);
        control.ThousandsSeparator = true;
        control.BackColor = raised;
        control.ForeColor = textColor;
        control.BorderStyle = BorderStyle.FixedSingle;
        control.Font = Theme.BodyFont;
        Theme.EnableDarkTheme(control);
    }

    private void AddField(TableLayoutPanel table, int row, string name, Control control, int height)
    {
        table.RowCount = row + 1;
        table.RowStyles.Add(new RowStyle(SizeType.Absolute, height));
        var label = new Label
        {
            Text = name,
            Dock = DockStyle.Fill,
            TextAlign = ContentAlignment.MiddleLeft,
            ForeColor = mutedColor,
            Font = Theme.SmallSemiboldFont,
            UseMnemonic = false
        };
        table.Controls.Add(label, 0, row);
        control.AccessibleName = name;
        control.Margin = new Padding(3, 4, 3, 4);
        table.Controls.Add(control, 1, row);
    }

    private void AddSpoolRow(int grams)
    {
        var panel = new Panel { Height = 42, BackColor = raised, Margin = new Padding(0, 0, 0, 6) };
        panel.Paint += (_, e) =>
        {
            using var pen = new Pen(lineColor);
            e.Graphics.DrawRectangle(pen, 0, 0, panel.Width - 1, panel.Height - 1);
        };
        var label = new Label
        {
            AutoSize = false,
            ForeColor = textColor,
            Font = Theme.RowTitleFont,
            TextAlign = ContentAlignment.MiddleLeft,
            BackColor = raised,
            UseMnemonic = false
        };
        var gramsLabel = new Label
        {
            AutoSize = false,
            Text = "Remaining (g)",
            ForeColor = mutedColor,
            Font = Theme.SmallFont,
            TextAlign = ContentAlignment.MiddleRight,
            BackColor = raised,
            UseMnemonic = false
        };
        var amount = new NumericUpDown
        {
            Minimum = 0,
            Maximum = weightInput.Value,
            Value = Math.Min(Math.Max(0, grams), (int)weightInput.Value),
            ThousandsSeparator = true,
            BackColor = panelColor,
            ForeColor = textColor,
            BorderStyle = BorderStyle.FixedSingle,
            Font = Theme.BodyFont,
            AccessibleName = "Remaining grams for spool " + (spoolRows.Count + 1)
        };
        Theme.EnableDarkTheme(amount);
        var remove = Theme.MakeButton("Remove", raised, Theme.Danger);
        remove.AutoSize = false;
        remove.Size = new Size(68, 28);
        remove.AccessibleName = "Remove spool " + (spoolRows.Count + 1);
        MainForm.AddFocusCue(remove);
        var row = new SpoolRow { Panel = panel, Label = label, GramsLabel = gramsLabel, Grams = amount, RemoveButton = remove };
        amount.ValueChanged += (_, _) => RelabelRows();
        remove.Click += (_, _) => RemoveSpoolRow(row);
        panel.Controls.AddRange([label, gramsLabel, amount, remove]);
        DpiLayout.ScaleTree(panel, uiScale);
        spoolRows.Add(row);
        spoolList.Controls.Add(panel);
        RelabelRows();
    }

    private void RemoveSpoolRow(SpoolRow row)
    {
        spoolRows.Remove(row);
        spoolList.Controls.Remove(row.Panel);
        row.Panel.Dispose();
        RelabelRows();
    }

    private void RelabelRows()
    {
        var openIndex = -1;
        var lowest = int.MaxValue;
        for (var i = 0; i < spoolRows.Count; i++)
        {
            var grams = (int)spoolRows[i].Grams.Value;
            if (openIndex >= 0 && grams >= lowest) continue;
            openIndex = i;
            lowest = grams;
        }
        for (var i = 0; i < spoolRows.Count; i++)
        {
            spoolRows[i].Label.Text = i == openIndex ? $"Spool {i + 1}  ·  open" : $"Spool {i + 1}";
            spoolRows[i].Label.ForeColor = i == openIndex ? Theme.Accent : textColor;
            spoolRows[i].Grams.AccessibleName = $"Remaining grams for spool {i + 1}";
            spoolRows[i].RemoveButton.AccessibleName = $"Remove spool {i + 1}";
        }
        emptyLabel.Visible = spoolRows.Count == 0;
        ResizeSpoolRows();
    }

    // Manual top-down layout so the rows always fit the panel width and the
    // scrolling panel never adds a horizontal scrollbar.
    private void ResizeSpoolRows()
    {
        if (spoolList.Controls.Count == 0) return;
        spoolList.SuspendLayout();
        try
        {
            var reserve = spoolList.VerticalScroll.Visible ? 0 : SystemInformation.VerticalScrollBarWidth;
            var width = Math.Max(S(392), spoolList.ClientSize.Width - reserve - spoolList.Padding.Horizontal - S(8));
            var y = spoolList.Padding.Top;
            foreach (Control control in spoolList.Controls)
            {
                if (!control.Visible) continue;
                var margin = control.Margin;
                control.SetBounds(spoolList.Padding.Left + margin.Left, y + margin.Top, width - margin.Horizontal, control.Height);
                y += margin.Top + control.Height + margin.Bottom;
            }
            spoolList.AutoScrollMinSize = new Size(0, y + spoolList.Padding.Bottom);

            foreach (var row in spoolRows)
            {
                row.Panel.Width = width;
                row.RemoveButton.Location = new Point(Math.Max(0, row.Panel.Width - S(74)), S(7));
                row.Grams.Location = new Point(Math.Max(0, row.Panel.Width - S(178)), S(7));
                row.Grams.Width = S(96);
                row.GramsLabel.Location = new Point(Math.Max(0, row.Panel.Width - S(288)), S(7));
                row.GramsLabel.Size = new Size(S(102), S(28));
                row.Label.Location = new Point(S(10), S(7));
                row.Label.Size = new Size(Math.Max(S(80), row.Panel.Width - S(308)), S(28));
            }
        }
        finally
        {
            spoolList.ResumeLayout(true);
        }
        spoolList.PerformLayout();
    }
}
