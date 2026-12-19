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

    private readonly ComboBox brandCombo = new();
    private readonly ComboBox typeCombo = new();
    private readonly ComboBox colorCombo = new();
    private readonly ComboBox diameterCombo = new();
    private readonly NumericUpDown weightInput = new();
    private readonly NumericUpDown priceInput = new();
    private readonly TextBox notesInput = new();
    private readonly FlowLayoutPanel spoolList = new();
    private readonly Label emptyLabel = new();
    private readonly List<SpoolRow> spoolRows = new();

    public SpoolEditForm(Spool? existing)
    {
        Text = existing is null ? "Add filament to inventory" : "Edit filament";
        Width = 520;
        Height = 690;
        MinimumSize = new Size(480, 580);
        StartPosition = FormStartPosition.CenterParent;
        FormBorderStyle = FormBorderStyle.FixedDialog;
        MinimizeBox = false;
        MaximizeBox = false;
        BackColor = ink;
        ForeColor = textColor;
        Font = new Font("Segoe UI", 9);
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
        root.RowStyles.Add(new RowStyle(SizeType.Absolute, 58));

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
        ConfigureCombo(brandCombo, brandOptions, selectedBrand);

        var typeOptions = ReferenceCatalog.TypesForBrand(selectedBrand).ToList();
        var selectedType = existing?.Type ?? ReferenceCatalog.DefaultTypeForBrand(selectedBrand);
        if (!string.IsNullOrWhiteSpace(selectedType) && !typeOptions.Contains(selectedType, StringComparer.OrdinalIgnoreCase))
            typeOptions.Add(selectedType);
        ConfigureCombo(typeCombo, typeOptions, selectedType);

        var colorOptions = ReferenceCatalog.ColorsForBrand(selectedBrand).ToList();
        var selectedColor = existing?.Color ?? "Black";
        if (!string.IsNullOrWhiteSpace(selectedColor) && !colorOptions.Contains(selectedColor, StringComparer.OrdinalIgnoreCase))
            colorOptions.Add(selectedColor);
        ConfigureCombo(colorCombo, colorOptions, selectedColor);

        ConfigureCombo(diameterCombo, ["1.75 mm", "2.85 mm", "3.00 mm"], existing?.Diameter ?? "1.75 mm");
        diameterCombo.DropDownStyle = ComboBoxStyle.DropDown;

        ConfigureNumber(weightInput, existing?.SpoolWeightGrams ?? 1000, 1, 100000);
        ConfigureMoney(priceInput, existing?.PricePerSpool ?? 0m, 0m, 1000000m);
        notesInput.Multiline = true;
        notesInput.ScrollBars = ScrollBars.Vertical;
        notesInput.Dock = DockStyle.Fill;
        notesInput.BackColor = raised;
        notesInput.ForeColor = textColor;
        notesInput.BorderStyle = BorderStyle.FixedSingle;
        notesInput.Text = existing?.Notes ?? "";

        AddField(fieldsTable, 0, "Brand", brandCombo, 38);
        AddField(fieldsTable, 1, "Filament type", typeCombo, 38);
        AddField(fieldsTable, 2, "Color", colorCombo, 38);
        AddField(fieldsTable, 3, "Filament diameter", diameterCombo, 38);
        AddField(fieldsTable, 4, "Spool weight (grams)", weightInput, 38);
        AddField(fieldsTable, 5, "Price per spool", priceInput, 38);
        AddField(fieldsTable, 6, "Notes", notesInput, 58);

        brandCombo.TextChanged += (_, _) =>
        {
            // Avoid rebuilding the type and color lists on every keystroke.
            if (!ReferenceCatalog.FilamentBrands.Contains(brandCombo.Text, StringComparer.OrdinalIgnoreCase) &&
                !string.Equals(brandCombo.Text, "Other", StringComparison.OrdinalIgnoreCase)) return;
            var availableTypes = ReferenceCatalog.TypesForBrand(brandCombo.Text);
            var keepType = availableTypes.Contains(typeCombo.Text, StringComparer.OrdinalIgnoreCase)
                ? typeCombo.Text
                : ReferenceCatalog.DefaultTypeForBrand(brandCombo.Text);
            typeCombo.BeginUpdate();
            typeCombo.Items.Clear();
            typeCombo.Items.AddRange(availableTypes.Cast<object>().ToArray());
            typeCombo.Text = keepType;
            typeCombo.EndUpdate();

            var availableColors = ReferenceCatalog.ColorsForBrand(brandCombo.Text);
            var keepColor = availableColors.Contains(colorCombo.Text, StringComparer.OrdinalIgnoreCase)
                ? colorCombo.Text
                : availableColors[0];
            colorCombo.BeginUpdate();
            colorCombo.Items.Clear();
            colorCombo.Items.AddRange(availableColors.Cast<object>().ToArray());
            colorCombo.Text = keepColor;
            colorCombo.EndUpdate();
        };

        var spoolPanel = new Panel
        {
            Dock = DockStyle.Fill,
            BackColor = panelColor,
            Padding = new Padding(16, 8, 16, 10),
            Margin = new Padding(0, 4, 0, 4)
        };
        var spoolHint = new Label
        {
            Dock = DockStyle.Top,
            Height = 58,
            Text = "SPOOLS — REMAINING GRAMS\n" +
                   "Each row is one physical spool and is edited separately. " +
                   "The open spool is always the spool with the lowest remaining grams.",
            ForeColor = mutedColor,
            BackColor = panelColor,
            Font = new Font("Segoe UI", 8.5f),
            TextAlign = ContentAlignment.MiddleLeft
        };
        spoolList.Dock = DockStyle.Fill;
        spoolList.FlowDirection = FlowDirection.TopDown;
        spoolList.WrapContents = false;
        spoolList.AutoScroll = true;
        spoolList.BackColor = panelColor;
        spoolList.Padding = new Padding(0, 2, 0, 2);
        spoolList.SizeChanged += (_, _) => ResizeSpoolRows();

        emptyLabel.AutoSize = false;
        emptyLabel.Height = 34;
        emptyLabel.ForeColor = mutedColor;
        emptyLabel.BackColor = panelColor;
        emptyLabel.Font = new Font("Segoe UI", 8.5f, FontStyle.Italic);
        emptyLabel.Text = "No spools. Use + Add full spool to add one.";
        emptyLabel.TextAlign = ContentAlignment.MiddleLeft;
        spoolList.Controls.Add(emptyLabel);

        spoolPanel.Controls.Add(spoolList);
        spoolPanel.Controls.Add(spoolHint);

        var buttons = new FlowLayoutPanel
        {
            Dock = DockStyle.Fill,
            Height = 58,
            FlowDirection = FlowDirection.RightToLeft,
            Padding = new Padding(8),
            BackColor = panelColor,
            Margin = Padding.Empty
        };
        var save = new Button
        {
            Text = "Save",
            DialogResult = DialogResult.OK,
            Size = new Size(100, 36),
            BackColor = Theme.Accent,
            ForeColor = ink,
            FlatStyle = FlatStyle.Flat,
            Font = new Font("Segoe UI", 9, FontStyle.Bold),
            AccessibleName = "Save"
        };
        save.FlatAppearance.BorderSize = 0;
        MainForm.AddFocusCue(save);
        MainForm.MakeRounded(save, 18);
        var cancel = new Button
        {
            Text = "Cancel",
            DialogResult = DialogResult.Cancel,
            Size = new Size(90, 36),
            BackColor = raised,
            ForeColor = textColor,
            FlatStyle = FlatStyle.Flat,
            AccessibleName = "Cancel"
        };
        cancel.FlatAppearance.BorderColor = lineColor;
        MainForm.AddFocusCue(cancel);
        MainForm.MakeRounded(cancel, 18);
        var addFullSpool = new Button
        {
            Text = "＋  Add full spool",
            Size = new Size(150, 36),
            BackColor = raised,
            ForeColor = textColor,
            FlatStyle = FlatStyle.Flat,
            Font = new Font("Segoe UI", 9),
            AccessibleName = "Add full spool"
        };
        addFullSpool.FlatAppearance.BorderColor = lineColor;
        MainForm.AddFocusCue(addFullSpool);
        MainForm.MakeRounded(addFullSpool, 18);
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

    private void ConfigureCombo(ComboBox combo, IEnumerable<string> values, string selected)
    {
        combo.DropDownStyle = ComboBoxStyle.DropDown;
        combo.Dock = DockStyle.Fill;
        combo.FlatStyle = FlatStyle.Flat;
        combo.BackColor = raised;
        combo.ForeColor = textColor;
        combo.Items.AddRange(values.Cast<object>().ToArray());
        combo.Text = selected;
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
            ForeColor = Theme.FieldLabel
        };
        table.Controls.Add(label, 0, row);
        control.AccessibleName = name;
        control.Margin = new Padding(3, 4, 3, 4);
        table.Controls.Add(control, 1, row);
    }

    private void AddSpoolRow(int grams)
    {
        var panel = new Panel { Height = 42, BackColor = raised, Margin = new Padding(0, 0, 0, 6) };
        var label = new Label
        {
            AutoSize = false,
            ForeColor = textColor,
            Font = new Font("Segoe UI", 9, FontStyle.Bold),
            TextAlign = ContentAlignment.MiddleLeft,
            BackColor = raised
        };
        var gramsLabel = new Label
        {
            AutoSize = false,
            Text = "Remaining (g)",
            ForeColor = mutedColor,
            Font = new Font("Segoe UI", 8.5f),
            TextAlign = ContentAlignment.MiddleRight,
            BackColor = raised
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
            Font = new Font("Segoe UI", 9),
            AccessibleName = "Remaining grams for spool " + (spoolRows.Count + 1)
        };
        var remove = new Button
        {
            Text = "Remove",
            Size = new Size(68, 28),
            BackColor = Theme.Hover,
            ForeColor = Theme.Danger,
            FlatStyle = FlatStyle.Flat,
            Font = new Font("Segoe UI", 8),
            AccessibleName = "Remove spool " + (spoolRows.Count + 1)
        };
        remove.FlatAppearance.BorderColor = lineColor;
        MainForm.AddFocusCue(remove);
        var row = new SpoolRow { Panel = panel, Label = label, GramsLabel = gramsLabel, Grams = amount, RemoveButton = remove };
        amount.ValueChanged += (_, _) => RelabelRows();
        remove.Click += (_, _) => RemoveSpoolRow(row);
        panel.Controls.AddRange([label, gramsLabel, amount, remove]);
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
            spoolRows[i].Grams.AccessibleName = $"Remaining grams for spool {i + 1}";
            spoolRows[i].RemoveButton.AccessibleName = $"Remove spool {i + 1}";
        }
        emptyLabel.Visible = spoolRows.Count == 0;
        ResizeSpoolRows();
    }

    private void ResizeSpoolRows()
    {
        var width = Math.Max(392, spoolList.ClientSize.Width - spoolList.Padding.Horizontal - 20);
        emptyLabel.Width = width;
        foreach (var row in spoolRows)
        {
            row.Panel.Width = width;
            row.RemoveButton.Location = new Point(Math.Max(0, row.Panel.Width - 74), 7);
            row.Grams.Location = new Point(Math.Max(0, row.Panel.Width - 178), 7);
            row.Grams.Width = 96;
            row.GramsLabel.Location = new Point(Math.Max(0, row.Panel.Width - 288), 7);
            row.GramsLabel.Size = new Size(102, 28);
            row.Label.Location = new Point(10, 7);
            row.Label.Size = new Size(Math.Max(80, row.Panel.Width - 308), 28);
        }
    }
}
