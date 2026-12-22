using System;
using System.Collections.Generic;
using System.Drawing;
using System.Windows.Forms;

namespace NiasWorkshop;

internal sealed class BackupForm : Form
{
    private readonly ListView list = new();
    public EmbeddedStore.BackupItem? SelectedBackup { get; private set; }

    public BackupForm(List<EmbeddedStore.BackupItem> backups)
    {
        var uiScale = DpiLayout.SystemScale();
        int S(int value) => Math.Max(1, (int)Math.Round(value * uiScale));

        Text = "Inventory backups";
        ClientSize = new Size(700, 440);
        MinimumSize = new Size(600, 340);
        StartPosition = FormStartPosition.CenterParent;
        FormBorderStyle = FormBorderStyle.FixedDialog;
        MinimizeBox = false;
        MaximizeBox = false;
        AutoScaleMode = AutoScaleMode.Dpi;
        BackColor = Theme.Ink;
        ForeColor = Theme.Text;
        Font = Theme.BodyFont;
        WindowAppearance.Attach(this);

        var heading = new Label
        {
            Text = "Choose a backup to restore. The current inventory is backed up first.",
            Dock = DockStyle.Top,
            Height = 46,
            TextAlign = ContentAlignment.MiddleLeft,
            Padding = new Padding(16, 10, 16, 0),
            ForeColor = Theme.Accent,
            BackColor = Theme.Ink,
            Font = Theme.SmallSemiboldFont,
            UseMnemonic = false
        };

        list.Dock = DockStyle.Fill;
        list.View = View.Details;
        list.FullRowSelect = true;
        list.HideSelection = false;
        list.MultiSelect = false;
        list.HeaderStyle = ColumnHeaderStyle.Nonclickable;
        list.OwnerDraw = true;
        list.BackColor = Theme.Panel;
        list.ForeColor = Theme.Text;
        list.Font = Theme.BodyFont;
        list.BorderStyle = BorderStyle.FixedSingle;
        list.AccessibleName = "Available inventory backups";
        Theme.EnableDarkTheme(list);
        list.Resize += (_, _) => FitColumns();
        list.ClientSizeChanged += (_, _) => FitColumns();
        list.DrawColumnHeader += (_, e) =>
        {
            var pad = ScaleFor(e.Graphics, 9);
            using (var background = new SolidBrush(Theme.Raised))
                e.Graphics.FillRectangle(background, e.Bounds);
            using (var pen = new Pen(Theme.Line))
                e.Graphics.DrawLine(pen, e.Bounds.Left, e.Bounds.Bottom - 1, e.Bounds.Right, e.Bounds.Bottom - 1);
            var bounds = PaddingBounds(e.Bounds, pad, 0);
            var align = e.ColumnIndex >= 0 && e.ColumnIndex < list.Columns.Count
                ? list.Columns[e.ColumnIndex].TextAlign
                : HorizontalAlignment.Left;
            var flags = TextFormatFlags.VerticalCenter | TextFormatFlags.SingleLine | TextFormatFlags.EndEllipsis |
                        TextFormatFlags.NoPrefix |
                        (align == HorizontalAlignment.Right ? TextFormatFlags.Right : TextFormatFlags.Left);
            TextRenderer.DrawText(e.Graphics, e.Header?.Text ?? "", Theme.SmallSemiboldFont, bounds, Theme.Muted, flags);
        };
        list.DrawItem += (_, e) =>
        {
            if (e.Item is null) return;
            bool selected = e.Item.Selected;
            using (var background = new SolidBrush(selected ? Theme.SelectedBg : Theme.Panel))
                e.Graphics.FillRectangle(background, e.Bounds);
            PaintRowLine(e.Graphics, e.Bounds);
            var bounds = PaddingBounds(e.Bounds, ScaleFor(e.Graphics, 9), 0);
            TextRenderer.DrawText(e.Graphics, e.Item.Text, list.Font, bounds,
                selected ? Theme.Accent : Theme.Text,
                TextFormatFlags.VerticalCenter | TextFormatFlags.SingleLine | TextFormatFlags.EndEllipsis |
                TextFormatFlags.NoPrefix | TextFormatFlags.Left);
        };
        list.DrawSubItem += (_, e) =>
        {
            if (e.Item is null) return;
            bool selected = e.Item.Selected;
            using (var background = new SolidBrush(selected ? Theme.SelectedBg : Theme.Panel))
                e.Graphics.FillRectangle(background, e.Bounds);
            PaintRowLine(e.Graphics, e.Bounds);
            var bounds = PaddingBounds(e.Bounds, ScaleFor(e.Graphics, 9), 0);
            var align = e.Header?.TextAlign ?? HorizontalAlignment.Left;
            var flags = TextFormatFlags.VerticalCenter | TextFormatFlags.SingleLine | TextFormatFlags.EndEllipsis |
                        TextFormatFlags.NoPrefix |
                        (align == HorizontalAlignment.Right ? TextFormatFlags.Right : TextFormatFlags.Left);
            TextRenderer.DrawText(e.Graphics, e.SubItem?.Text ?? "", list.Font, bounds,
                selected ? (e.ColumnIndex == 0 ? Theme.Accent : Theme.Text) : Theme.SoftText, flags);
        };
        list.Columns.Add("Saved", S(190));
        list.Columns.Add("Filament", S(74), HorizontalAlignment.Right);
        list.Columns.Add("Resin", S(66), HorizontalAlignment.Right);
        list.Columns.Add("Nozzles", S(76), HorizontalAlignment.Right);
        list.Columns.Add("Shopping", S(82), HorizontalAlignment.Right);
        list.Columns.Add("Generation", S(88), HorizontalAlignment.Right);
        foreach (var backup in backups)
        {
            var savedText = backup.SavedAtUtc.HasValue
                ? backup.SavedAtUtc.Value.ToLocalTime().ToString("yyyy-MM-dd HH:mm:ss")
                : "Unknown date";
            var item = new ListViewItem(savedText) { Tag = backup };
            item.SubItems.Add((backup.Data.Spools?.Count ?? 0).ToString());
            item.SubItems.Add((backup.Data.ResinBottles?.Count ?? 0).ToString());
            item.SubItems.Add((backup.Data.Nozzles?.Count ?? 0).ToString());
            item.SubItems.Add((backup.Data.ShoppingList?.Count ?? 0).ToString());
            item.SubItems.Add(backup.Generation.ToString());
            list.Items.Add(item);
        }
        if (list.Items.Count > 0) list.Items[0].Selected = true;
        list.DoubleClick += (_, _) => AcceptSelection();

        var body = new Panel
        {
            Dock = DockStyle.Fill,
            BackColor = Theme.Ink,
            Padding = new Padding(16, 2, 16, 8)
        };
        body.Controls.Add(list);

        var buttons = new FlowLayoutPanel
        {
            Dock = DockStyle.Bottom,
            Height = 56,
            FlowDirection = FlowDirection.RightToLeft,
            Padding = new Padding(12, 12, 12, 10),
            BackColor = Theme.Panel
        };
        buttons.Paint += (_, e) =>
        {
            using var pen = new Pen(Theme.Line);
            e.Graphics.DrawLine(pen, 0, 0, buttons.Width, 0);
        };
        var restore = Theme.MakePrimaryButton("Restore selected");
        restore.AutoSize = false;
        restore.Size = new Size(140, 34);
        restore.Margin = new Padding(8, 0, 0, 0);
        restore.AccessibleName = "Restore selected backup";
        MainForm.AddFocusCue(restore);
        restore.Click += (_, _) => AcceptSelection();
        var cancel = Theme.MakeButton("Cancel", Theme.Raised, Theme.Text);
        cancel.AutoSize = false;
        cancel.DialogResult = DialogResult.Cancel;
        cancel.Size = new Size(90, 34);
        cancel.Margin = Padding.Empty;
        cancel.AccessibleName = "Cancel";
        MainForm.AddFocusCue(cancel);
        buttons.Controls.Add(restore);
        buttons.Controls.Add(cancel);
        Controls.Add(body);
        Controls.Add(heading);
        Controls.Add(buttons);
        AcceptButton = restore;
        CancelButton = cancel;

        DpiLayout.ScaleTree(this, uiScale);
    }

    // Keep the last column stretched across the remaining client width so the
    // dark owner-drawn header covers the whole list (no light strip at right).
    private void FitColumns()
    {
        if (list.Columns.Count < 6) return;
        var scale = DpiLayout.SystemScale();
        int Px(int value) => Math.Max(1, (int)Math.Round(value * scale));
        var widths = new[] { 190, 74, 66, 76, 82 };
        var fixedWidth = 0;
        for (var i = 0; i < widths.Length; i++)
        {
            var width = Px(widths[i]);
            fixedWidth += width;
            if (list.Columns[i].Width != width) list.Columns[i].Width = width;
        }
        var available = Math.Max(0, list.ClientSize.Width - 2);
        var last = Math.Max(Px(88), available - fixedWidth);
        if (list.Columns[5].Width != last) list.Columns[5].Width = last;
    }

    private static int ScaleFor(Graphics graphics, int value) =>
        Math.Max(1, (int)Math.Round(value * Math.Max(1f, graphics.DpiX / 96f)));

    private static Rectangle PaddingBounds(Rectangle bounds, int horizontal, int vertical)
    {
        var result = Rectangle.Inflate(bounds, -horizontal, -vertical);
        if (result.Width < 1) result.Width = 1;
        if (result.Height < 1) result.Height = 1;
        return result;
    }

    private static void PaintRowLine(Graphics graphics, Rectangle bounds)
    {
        using var pen = new Pen(Theme.Line);
        graphics.DrawLine(pen, bounds.Left, bounds.Bottom - 1, bounds.Right, bounds.Bottom - 1);
    }

    private void AcceptSelection()
    {
        if (list.SelectedItems.Count == 0 || list.SelectedItems[0].Tag is not EmbeddedStore.BackupItem backup) return;
        SelectedBackup = backup;
        DialogResult = DialogResult.OK;
        Close();
    }
}
