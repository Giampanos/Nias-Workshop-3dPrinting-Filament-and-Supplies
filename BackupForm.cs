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
        BackColor = Theme.Ink;
        ForeColor = Theme.Text;
        Font = new Font("Segoe UI", 9);
        WindowAppearance.Attach(this);

        var heading = new Label
        {
            Text = "Choose a backup to restore. The current inventory is backed up first.",
            Dock = DockStyle.Top,
            Height = 48,
            TextAlign = ContentAlignment.MiddleLeft,
            Padding = new Padding(16, 0, 16, 0),
            ForeColor = Theme.Muted,
            BackColor = Theme.Panel
        };
        list.Dock = DockStyle.Fill;
        list.View = View.Details;
        list.FullRowSelect = true;
        list.HideSelection = false;
        list.MultiSelect = false;
        list.HeaderStyle = ColumnHeaderStyle.Nonclickable;
        list.BackColor = Theme.Raised;
        list.ForeColor = Theme.Text;
        list.BorderStyle = BorderStyle.FixedSingle;
        list.AccessibleName = "Available inventory backups";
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
            BackColor = Theme.Panel
        };
        var restore = new Button
        {
            Text = "Restore selected",
            Size = new Size(130, 36),
            BackColor = Theme.Accent,
            ForeColor = Theme.Ink,
            FlatStyle = FlatStyle.Flat,
            Font = new Font("Segoe UI", 9, FontStyle.Bold),
            AccessibleName = "Restore selected backup"
        };
        restore.FlatAppearance.BorderSize = 0;
        MainForm.AddFocusCue(restore);
        MainForm.MakeRounded(restore, 18);
        restore.Click += (_, _) => AcceptSelection();
        var cancel = new Button
        {
            Text = "Cancel",
            DialogResult = DialogResult.Cancel,
            Size = new Size(90, 36),
            BackColor = Theme.Raised,
            ForeColor = Theme.Text,
            FlatStyle = FlatStyle.Flat,
            AccessibleName = "Cancel"
        };
        cancel.FlatAppearance.BorderColor = Theme.Line;
        MainForm.AddFocusCue(cancel);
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
