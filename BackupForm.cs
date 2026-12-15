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
