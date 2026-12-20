using System;
using System.Collections.Generic;
using System.Drawing;
using System.Linq;
using System.Windows.Forms;

namespace NiasWorkshop;

internal sealed class EntryForm : Form
{
    private readonly TableLayoutPanel table = new() { Dock = DockStyle.Fill, ColumnCount = 2, AutoScroll = true, Padding = new Padding(16, 12, 16, 8) };
    private readonly Dictionary<string, Control> fields = new();
    private readonly Dictionary<string, Label> labels = new();
    private readonly Dictionary<string, int> fieldRows = new();
    private readonly float uiScale;
    private int row;

    public EntryForm(string title, string saveText = "Save")
    {
        uiScale = DpiLayout.SystemScale();
        Text = title;
        Width = 460;
        Height = 600;
        StartPosition = FormStartPosition.CenterParent;
        FormBorderStyle = FormBorderStyle.FixedDialog;
        MinimizeBox = false;
        MaximizeBox = false;
        AutoScaleMode = AutoScaleMode.Dpi;
        BackColor = Theme.Ink;
        ForeColor = Theme.Text;
        Font = Theme.BodyFont;
        WindowAppearance.Attach(this);

        table.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 42));
        table.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 58));
        table.BackColor = Theme.Ink;
        // A trailing percent spacer absorbs the unused height; without it the
        // layout panel stretches the last field row across the whole viewport.
        table.RowCount = 1;
        table.RowStyles.Add(new RowStyle(SizeType.Percent, 100));
        Controls.Add(table);

        var buttons = new FlowLayoutPanel
        {
            Dock = DockStyle.Bottom,
            Height = 56,
            FlowDirection = FlowDirection.RightToLeft,
            Padding = new Padding(12, 10, 12, 10),
            BackColor = Theme.Panel
        };
        buttons.Paint += (_, e) =>
        {
            using var pen = new Pen(Theme.Line);
            e.Graphics.DrawLine(pen, 0, 0, buttons.Width, 0);
        };
        var save = Theme.MakePrimaryButton(saveText);
        save.AutoSize = false;
        save.DialogResult = DialogResult.OK;
        save.Size = new Size(100, 34);
        save.Margin = new Padding(0);
        save.AccessibleName = saveText;
        MainForm.AddFocusCue(save);
        var cancel = Theme.MakeButton("Cancel", Theme.Raised, Theme.Text);
        cancel.AutoSize = false;
        cancel.DialogResult = DialogResult.Cancel;
        cancel.Size = new Size(90, 34);
        cancel.Margin = new Padding(8, 0, 0, 0);
        cancel.AccessibleName = "Cancel";
        MainForm.AddFocusCue(cancel);
        buttons.Controls.Add(save);
        buttons.Controls.Add(cancel);
        Controls.Add(buttons);
        AcceptButton = save;
        CancelButton = cancel;

        // Geometry above is authored at 96 DPI; scale it so fonts and spacing
        // stay proportional on high-DPI displays. Fields added later are
        // scaled individually as they appear.
        DpiLayout.ScaleTree(this, uiScale);
    }

    private int S(int value) => Math.Max(1, (int)Math.Round(value * uiScale));

    public void AddText(string name, string value = "")
    {
        var control = new TextBox
        {
            Text = value,
            Dock = DockStyle.Fill,
            BackColor = Theme.Raised,
            ForeColor = Theme.Text,
            BorderStyle = BorderStyle.FixedSingle,
            Font = Theme.BodyFont,
            Multiline = name == "Notes"
        };
        Theme.EnableDarkTheme(control);
        AddField(name, control);
    }

    public ComboBox AddCombo(string name, IEnumerable<string> values, string? selected = null)
    {
        var control = new Theme.DarkComboBox { Dock = DockStyle.Fill };
        ConfigureCombo(control, values, selected);
        AddField(name, control);
        return control;
    }

    public ComboBox AddEditableCombo(string name, IEnumerable<string> values, string? selected = null)
    {
        var control = new Theme.DarkComboBox { Dock = DockStyle.Fill, DropDownStyle = ComboBoxStyle.DropDown };
        ConfigureCombo(control, values, selected);
        AddField(name, control);
        return control;
    }

    private static void ConfigureCombo(ComboBox control, IEnumerable<string> values, string? selected)
    {
        var options = values.ToList();
        if (!string.IsNullOrWhiteSpace(selected) && !options.Contains(selected!, StringComparer.OrdinalIgnoreCase))
            options.Add(selected!);
        control.Items.AddRange(options.Cast<object>().ToArray());
        if (!string.IsNullOrWhiteSpace(selected))
            control.SelectedItem = options.FirstOrDefault(option => string.Equals(option, selected, StringComparison.OrdinalIgnoreCase)) ?? control.Items[0];
        else if (control.Items.Count > 0)
            control.SelectedIndex = 0;
    }

    public void AddNumber(string name, int value, int min, int max)
    {
        var control = new NumericUpDown
        {
            Dock = DockStyle.Fill,
            Minimum = min,
            Maximum = max,
            Value = Math.Min(Math.Max(value, min), max),
            ThousandsSeparator = true,
            BackColor = Theme.Raised,
            ForeColor = Theme.Text,
            BorderStyle = BorderStyle.FixedSingle,
            Font = Theme.BodyFont
        };
        Theme.EnableDarkTheme(control);
        AddField(name, control);
    }

    public void AddMoney(string name, decimal value, decimal min, decimal max)
    {
        var control = new NumericUpDown
        {
            Dock = DockStyle.Fill,
            DecimalPlaces = 2,
            Increment = 0.5m,
            Minimum = min,
            Maximum = max,
            Value = Math.Min(Math.Max(value, min), max),
            ThousandsSeparator = true,
            BackColor = Theme.Raised,
            ForeColor = Theme.Text,
            BorderStyle = BorderStyle.FixedSingle,
            Font = Theme.BodyFont
        };
        Theme.EnableDarkTheme(control);
        AddField(name, control);
    }

    private void AddField(string name, Control control)
    {
        // Replace the trailing spacer with this field's fixed row, then put
        // the spacer back at the end.
        table.RowStyles.RemoveAt(table.RowStyles.Count - 1);
        table.RowStyles.Add(new RowStyle(SizeType.Absolute, S(48)));
        table.RowStyles.Add(new RowStyle(SizeType.Percent, 100));
        table.RowCount = row + 2;
        var label = new Label
        {
            Text = name,
            Dock = DockStyle.Fill,
            TextAlign = ContentAlignment.MiddleLeft,
            ForeColor = Theme.Muted,
            Font = Theme.SmallSemiboldFont,
            UseMnemonic = false
        };
        table.Controls.Add(label, 0, row);
        control.AccessibleName = name;
        control.Margin = new Padding(S(3), S(5), S(3), S(5));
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
        table.RowStyles[fieldRows[name]].Height = visible ? S(48) : 0;
        table.PerformLayout();
    }

    public string Value(string name) => fields[name] switch { ComboBox c => c.Text.Trim(), TextBox t => t.Text.Trim(), _ => "" };
    public int Number(string name) => fields[name] is NumericUpDown n ? (int)n.Value : 0;
    public decimal Money(string name) => fields[name] is NumericUpDown n ? n.Value : 0m;
}
