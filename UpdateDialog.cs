using System;
using System.Drawing;
using System.Net;
using System.Threading.Tasks;
using System.Windows.Forms;

namespace NiasWorkshop;

// Small modal progress window used while a release is downloaded and verified.
internal sealed class UpdateProgressDialog : Form
{
    private sealed class AccentProgressBar : Control
    {
        private int value;

        public AccentProgressBar()
        {
            SetStyle(ControlStyles.AllPaintingInWmPaint | ControlStyles.OptimizedDoubleBuffer | ControlStyles.UserPaint | ControlStyles.ResizeRedraw, true);
            TabStop = false;
        }

        public int Value
        {
            get => value;
            set
            {
                var clamped = Math.Max(0, Math.Min(100, value));
                if (this.value == clamped) return;
                this.value = clamped;
                Invalidate();
            }
        }

        protected override void OnPaint(PaintEventArgs e)
        {
            e.Graphics.Clear(Theme.Track);
            if (value <= 0) return;
            var width = Math.Max(1, (int)Math.Round(Width * (value / 100.0)));
            using var brush = new SolidBrush(Theme.Accent);
            e.Graphics.FillRectangle(brush, 0, 0, width, Height);
        }
    }

    private readonly UpdateCheckResult update;
    private readonly string latestVersion;
    private readonly AccentProgressBar progressBar;
    private readonly Label statusLabel;
    private readonly Button closeButton;
    private bool finished;

    public bool Succeeded;
    public string DownloadedPath = "";
    public string Error = "";

    public UpdateProgressDialog(UpdateCheckResult update)
    {
        this.update = update ?? throw new ArgumentNullException(nameof(update));
        latestVersion = UpdateChecker.NormalizeVersion(update.LatestVersion);
        Text = "Updating Nias Workshop";
        BackColor = Theme.Ink;
        ForeColor = Theme.Text;
        Font = Theme.BodyFont;
        AutoScaleMode = AutoScaleMode.Dpi;
        WindowAppearance.Attach(this);
        FormBorderStyle = FormBorderStyle.FixedDialog;
        StartPosition = FormStartPosition.CenterParent;
        MaximizeBox = false;
        MinimizeBox = false;
        ShowInTaskbar = false;
        ShowIcon = false;
        ControlBox = false;
        ClientSize = new Size(500, 196);

        var title = new Label
        {
            Text = "Downloading version " + latestVersion,
            AutoSize = false,
            ForeColor = Theme.Text,
            BackColor = Theme.Ink,
            Font = Theme.DialogTitleFont,
            UseMnemonic = false,
            Bounds = new Rectangle(22, 20, 456, 34)
        };
        Controls.Add(title);

        statusLabel = new Label
        {
            Text = "Connecting to GitHub...",
            AutoSize = false,
            ForeColor = Theme.Muted,
            BackColor = Theme.Ink,
            Font = Theme.RowDetailFont,
            UseMnemonic = false,
            Bounds = new Rectangle(22, 62, 456, 38)
        };
        Controls.Add(statusLabel);

        progressBar = new AccentProgressBar
        {
            Bounds = new Rectangle(22, 112, 456, 6),
            AccessibleName = "Download progress"
        };
        Controls.Add(progressBar);

        closeButton = Theme.MakeButton("Close", Theme.Raised, Theme.Text);
        closeButton.AutoSize = false;
        closeButton.Bounds = new Rectangle(398, 146, 80, 32);
        closeButton.Visible = false;
        closeButton.AccessibleName = "Close update dialog";
        MainForm.AddFocusCue(closeButton);
        closeButton.Click += (_, _) => Close();
        Controls.Add(closeButton);

        FormClosing += (_, e) =>
        {
            if (!finished) e.Cancel = true;
        };

        DpiLayout.ScaleTree(this, DpiLayout.SystemScale());
    }

    protected override void OnShown(EventArgs e)
    {
        base.OnShown(e);
        Task.Run(() => RunDownload());
    }

    private void RunDownload()
    {
        try
        {
            var path = UpdateInstaller.BuildDownloadPath(latestVersion);
            UpdateInstaller.Download(update.DownloadUrl, path, percent => ReportProgress(percent));
            var error = UpdateInstaller.Validate(path, latestVersion, update.ExpectedSha256);
            if (!string.IsNullOrEmpty(error))
            {
                try { if (System.IO.File.Exists(path)) System.IO.File.Delete(path); }
                catch { }
                Finish(false, error!);
                return;
            }
            DownloadedPath = path;
            Finish(true, "Update downloaded and verified. Restarting...");
        }
        catch (WebException)
        {
            Finish(false, "Could not download the update. Check your internet connection and try again.");
        }
        catch
        {
            Finish(false, "Could not download the update. Try again later.");
        }
    }

    private void ReportProgress(int percent)
    {
        Post(() =>
        {
            if (finished) return;
            if (percent > 0) progressBar.Value = Math.Max(0, Math.Min(100, percent));
            statusLabel.Text = percent >= 100
                ? "Verifying the downloaded file..."
                : "Downloading from GitHub... " + percent + "%";
        });
    }

    private void Finish(bool success, string message)
    {
        Post(() =>
        {
            if (finished) return;
            finished = true;
            Succeeded = success;
            if (success)
            {
                progressBar.Value = 100;
                statusLabel.Text = message;
                DialogResult = DialogResult.OK;
                Close();
                return;
            }

            Error = message;
            ControlBox = true;
            statusLabel.ForeColor = Theme.Danger;
            statusLabel.Text = message;
            progressBar.Visible = false;
            closeButton.Visible = true;
            closeButton.Focus();
        });
    }

    private void Post(Action action)
    {
        if (IsDisposed || Disposing || !IsHandleCreated || action is null) return;
        try { BeginInvoke(action); }
        catch (ObjectDisposedException) { }
        catch (InvalidOperationException) { }
    }
}
