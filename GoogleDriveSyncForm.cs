using System;
using System.Drawing;
using System.Windows.Forms;

namespace NiasWorkshop;

internal sealed class GoogleDriveSyncForm : Form
{
    private readonly Label pathLabel = new();
    private readonly Label lastSyncedLabel = new();
    private readonly Label messageLabel = new();
    private readonly CheckBox autoSyncCheck = new();
    private readonly Button autoDetectButton;
    private readonly Button chooseFileButton;
    private readonly Button syncNowButton;
    private readonly Button pullButton;
    private readonly Button pushButton;
    private readonly Button disconnectButton;
    private bool updating;

    public event Action? AutoDetectRequested;
    public event Action? ChooseFileRequested;
    public event Action? SyncNowRequested;
    public event Action? PullRequested;
    public event Action? PushRequested;
    public event Action? DisconnectRequested;
    public event Action<bool>? AutoSyncChanged;

    public GoogleDriveSyncForm(GoogleDriveSyncSettings settings, string? message, bool isError)
    {
        var uiScale = DpiLayout.SystemScale();
        Text = "Google Drive sync";
        ClientSize = new Size(760, 560);
        MinimumSize = new Size(680, 520);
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
            Text = "Google Drive Sync (Android + Windows)",
            Location = new Point(18, 16),
            Size = new Size(724, 30),
            ForeColor = Theme.Accent,
            BackColor = Theme.Ink,
            Font = Theme.DialogHeadingFont,
            TextAlign = ContentAlignment.MiddleLeft,
            UseMnemonic = false
        };
        var intro = new Label
        {
            Text = "Keep this PC and the companion Android app in sync through the JSON file that Google Drive for Desktop " +
                   "keeps in your My Drive folder. No Google sign-in, OAuth or API key is needed in this app.",
            Location = new Point(18, 50),
            Size = new Size(724, 38),
            ForeColor = Theme.Muted,
            BackColor = Theme.Ink,
            Font = Theme.BodyFont,
            UseMnemonic = false
        };

        var statusPanel = new Panel
        {
            Location = new Point(18, 98),
            Size = new Size(724, 132),
            BackColor = Theme.Panel
        };
        statusPanel.Paint += (_, e) =>
        {
            using var pen = new Pen(Theme.Line);
            e.Graphics.DrawRectangle(pen, 0, 0, statusPanel.Width - 1, statusPanel.Height - 1);
        };
        pathLabel.Location = new Point(14, 12);
        pathLabel.Size = new Size(696, 40);
        pathLabel.ForeColor = Theme.Text;
        pathLabel.BackColor = Theme.Panel;
        pathLabel.Font = Theme.BodyFont;
        pathLabel.AutoEllipsis = true;
        pathLabel.UseMnemonic = false;
        lastSyncedLabel.Location = new Point(14, 54);
        lastSyncedLabel.Size = new Size(696, 22);
        lastSyncedLabel.ForeColor = Theme.Muted;
        lastSyncedLabel.BackColor = Theme.Panel;
        lastSyncedLabel.Font = Theme.BodyFont;
        lastSyncedLabel.AutoEllipsis = true;
        lastSyncedLabel.UseMnemonic = false;
        messageLabel.Location = new Point(14, 80);
        messageLabel.Size = new Size(696, 40);
        messageLabel.ForeColor = Theme.SoftText;
        messageLabel.BackColor = Theme.Panel;
        messageLabel.Font = Theme.BodyFont;
        messageLabel.AutoEllipsis = true;
        messageLabel.UseMnemonic = false;
        statusPanel.Controls.AddRange([pathLabel, lastSyncedLabel, messageLabel]);

        autoDetectButton = MakeActionButton("Auto-detect & Enable", 18, 244, 208);
        chooseFileButton = MakeActionButton("Choose file...", 236, 244, 136);
        syncNowButton = Theme.MakePrimaryButton("Sync now");
        syncNowButton.AutoSize = false;
        syncNowButton.Location = new Point(18, 290);
        syncNowButton.Size = new Size(126, 38);
        syncNowButton.Margin = Padding.Empty;
        syncNowButton.AccessibleName = "Sync now";
        MainForm.AddFocusCue(syncNowButton);
        pullButton = MakeActionButton("Pull from Drive", 154, 290, 156);
        pushButton = MakeActionButton("Push to Drive", 320, 290, 136);

        autoSyncCheck.Text = "Auto-sync";
        autoSyncCheck.Location = new Point(18, 346);
        autoSyncCheck.Size = new Size(112, 26);
        autoSyncCheck.ForeColor = Theme.Text;
        autoSyncCheck.BackColor = Theme.Ink;
        autoSyncCheck.Font = Theme.BodyFont;
        autoSyncCheck.UseMnemonic = false;
        autoSyncCheck.AccessibleName = "Auto-sync";
        var autoSyncNote = new Label
        {
            Text = "Push ~2 s after local changes; pull ~1.5 s after Drive updates.",
            Location = new Point(136, 346),
            Size = new Size(606, 26),
            ForeColor = Theme.Muted,
            BackColor = Theme.Ink,
            Font = Theme.RowDetailFont,
            TextAlign = ContentAlignment.MiddleLeft,
            UseMnemonic = false
        };

        disconnectButton = MakeActionButton("Disconnect", 18, 392, 126);
        disconnectButton.ForeColor = Theme.Danger;

        var footerNote = new Label
        {
            Text = "Sync format: NiasWorkshopInventoryBackup, Version 1, SchemaVersion 2. " +
                   "Disconnect clears this PC's sync settings and leaves the JSON file in Google Drive untouched.",
            Location = new Point(18, 442),
            Size = new Size(724, 48),
            ForeColor = Theme.Muted,
            BackColor = Theme.Ink,
            Font = Theme.RowDetailFont,
            UseMnemonic = false
        };

        var closeButton = Theme.MakeButton("Close", Theme.Raised, Theme.Text);
        closeButton.AutoSize = false;
        closeButton.Location = new Point(642, 508);
        closeButton.Size = new Size(100, 36);
        closeButton.Margin = Padding.Empty;
        closeButton.DialogResult = DialogResult.Cancel;
        closeButton.AccessibleName = "Close";
        MainForm.AddFocusCue(closeButton);

        autoDetectButton.Click += (_, _) => AutoDetectRequested?.Invoke();
        chooseFileButton.Click += (_, _) => ChooseFileRequested?.Invoke();
        syncNowButton.Click += (_, _) => SyncNowRequested?.Invoke();
        pullButton.Click += (_, _) => PullRequested?.Invoke();
        pushButton.Click += (_, _) => PushRequested?.Invoke();
        disconnectButton.Click += (_, _) => DisconnectRequested?.Invoke();
        autoSyncCheck.CheckedChanged += (_, _) =>
        {
            if (!updating) AutoSyncChanged?.Invoke(autoSyncCheck.Checked);
        };

        Controls.AddRange([
            heading, intro, statusPanel, autoDetectButton, chooseFileButton, syncNowButton,
            pullButton, pushButton, autoSyncCheck, autoSyncNote, disconnectButton, footerNote, closeButton
        ]);
        CancelButton = closeButton;
        DpiLayout.ScaleTree(this, uiScale);
        UpdateState(settings, false, message, isError);
    }

    private static Button MakeActionButton(string text, int x, int y, int width)
    {
        var button = Theme.MakeButton(text, Theme.Raised, Theme.Text);
        button.AutoSize = false;
        button.Location = new Point(x, y);
        button.Size = new Size(width, 38);
        button.Margin = Padding.Empty;
        button.AccessibleName = MainForm.CleanButtonText(text);
        MainForm.AddFocusCue(button);
        return button;
    }

    public void UpdateState(GoogleDriveSyncSettings settings, bool busy, string? message, bool isError)
    {
        updating = true;
        try
        {
            var hasPath = !string.IsNullOrWhiteSpace(settings.SyncFilePath);
            pathLabel.Text = hasPath
                ? "Sync file: " + settings.SyncFilePath
                : "Not connected. Use Auto-detect & Enable or Choose file... to connect a Google Drive sync file.";
            lastSyncedLabel.Text = settings.LastSyncedUtc.HasValue
                ? "Last synced: " + settings.LastSyncedUtc.Value.ToLocalTime().ToString("yyyy-MM-dd HH:mm:ss") +
                  "  (UTC " + settings.LastSyncedUtc.Value.ToUniversalTime().ToString("yyyy-MM-dd HH:mm:ss") + ")"
                : "Last synced: never";
            messageLabel.Text = string.IsNullOrWhiteSpace(message)
                ? (settings.Enabled ? "Google Drive sync is enabled." : "Google Drive sync is off.")
                : message;
            messageLabel.ForeColor = isError ? Theme.Danger : Theme.SoftText;
            autoSyncCheck.Checked = settings.AutoSync;
            autoSyncCheck.Enabled = !busy && settings.Enabled;
            autoDetectButton.Enabled = !busy;
            chooseFileButton.Enabled = !busy;
            syncNowButton.Enabled = !busy && settings.Enabled && hasPath;
            pullButton.Enabled = !busy && settings.Enabled && hasPath;
            pushButton.Enabled = !busy && settings.Enabled && hasPath;
            disconnectButton.Enabled = !busy && settings.Enabled;
            syncNowButton.Text = busy ? "Syncing..." : "Sync now";
        }
        finally
        {
            updating = false;
        }
    }
}
