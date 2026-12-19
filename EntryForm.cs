using System;
using System.Collections.Generic;
using System.Drawing;
using System.Linq;
using System.Windows.Forms;

namespace NiasWorkshop;

internal sealed class EntryForm : Form
{
    private readonly TableLayoutPanel table = new() { Dock = DockStyle.Fill, ColumnCount = 2, AutoScroll = true, Padding = new Padding(16) };
    private readonly Dictionary<string, Control> fields = new();
    private readonly Dictionary<string, Label> labels = new();
    private readonly Dictionary<string, int> fieldRows = new();
    private int row;

    public EntryForm(string title, string saveText = "Save")
    {
        Text = title; Width = 430; Height = 600; StartPosition = FormStartPosition.CenterParent;
        FormBorderStyle = FormBorderStyle.FixedDialog; MinimizeBox = false; MaximizeBox = false;
        BackColor = Theme.Ink; ForeColor = Theme.Text;
        Font = new Font("Segoe UI", 9);
        WindowAppearance.Attach(this);
        table.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 42)); table.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 58));
        table.BackColor = BackColor;
        Controls.Add(table);
        var buttons = new FlowLayoutPanel { Dock = DockStyle.Bottom, Height = 58, FlowDirection = FlowDirection.RightToLeft, Padding = new Padding(8), BackColor = Theme.Panel };
        var save = new Button { Text = saveText, DialogResult = DialogResult.OK, Size = new Size(100, 36), BackColor = Theme.Accent, ForeColor = Theme.Ink, FlatStyle = FlatStyle.Flat, Font = new Font("Segoe UI", 9, FontStyle.Bold), AccessibleName = saveText };
        save.FlatAppearance.BorderSize = 0;
        MainForm.AddFocusCue(save);
        MainForm.MakeRounded(save, 18);
        var cancel = new Button { Text = "Cancel", DialogResult = DialogResult.Cancel, Size = new Size(90, 36), BackColor = Theme.Raised, ForeColor = Theme.Text, FlatStyle = FlatStyle.Flat, AccessibleName = "Cancel" };
        cancel.FlatAppearance.BorderColor = Theme.Line;
        MainForm.AddFocusCue(cancel);
        MainForm.MakeRounded(cancel, 18);
        buttons.Controls.Add(save); buttons.Controls.Add(cancel); Controls.Add(buttons); AcceptButton = save; CancelButton = cancel;
    }

    public void AddText(string name, string value = "")
    {
        var control = new TextBox { Text = value, Dock = DockStyle.Fill, BackColor = Theme.Raised, ForeColor = Theme.Text, BorderStyle = BorderStyle.FixedSingle, Multiline = name == "Notes" };
        AddField(name, control);
    }

    public ComboBox AddCombo(string name, IEnumerable<string> values, string? selected = null)
    {
        var control = new ComboBox { Dock = DockStyle.Fill, DropDownStyle = ComboBoxStyle.DropDown, BackColor = Theme.Raised, ForeColor = Theme.Text, FlatStyle = FlatStyle.Flat };
        control.Items.AddRange(values.Cast<object>().ToArray());
        if (selected is not null) control.Text = selected;
        AddField(name, control);
        return control;
    }

    public void AddNumber(string name, int value, int min, int max)
    {
        var control = new NumericUpDown { Dock = DockStyle.Fill, Minimum = min, Maximum = max, Value = Math.Min(Math.Max(value, min), max), ThousandsSeparator = true, BackColor = Theme.Raised, ForeColor = Theme.Text, BorderStyle = BorderStyle.FixedSingle };
        AddField(name, control);
    }

    public void AddMoney(string name, decimal value, decimal min, decimal max)
    {
        var control = new NumericUpDown { Dock = DockStyle.Fill, DecimalPlaces = 2, Increment = 0.5m, Minimum = min, Maximum = max, Value = Math.Min(Math.Max(value, min), max), ThousandsSeparator = true, BackColor = Theme.Raised, ForeColor = Theme.Text, BorderStyle = BorderStyle.FixedSingle };
        AddField(name, control);
    }

    private void AddField(string name, Control control)
    {
        table.RowCount = row + 1;
        table.RowStyles.Add(new RowStyle(SizeType.Absolute, 48));
        var label = new Label { Text = name, Dock = DockStyle.Fill, TextAlign = ContentAlignment.MiddleLeft, ForeColor = Theme.FieldLabel };
        table.Controls.Add(label, 0, row);
        control.AccessibleName = name;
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
