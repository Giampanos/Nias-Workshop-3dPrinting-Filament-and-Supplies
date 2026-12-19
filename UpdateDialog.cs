using System;
using System.Drawing;
using System.Net;
using System.Threading.Tasks;
using System.Windows.Forms;

namespace NiasWorkshop;

// Small modal progress window used while a release is downloaded and verified.
internal sealed class UpdateProgressDialog : Form
{
    private readonly UpdateCheckResult update;
    private readonly string latestVersion;
    private readonly ProgressBar progressBar;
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
        BackColor = Theme.Panel;
        ForeColor = Theme.Text;
        Font = new Font("Segoe UI", 9F);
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
            BackColor = Theme.Panel,
            Font = new Font("Segoe UI Semibold", 12F),
            UseMnemonic = false,
            Bounds = new Rectangle(22, 20, 456, 28)
        };
        Controls.Add(title);

        statusLabel = new Label
        {
            Text = "Connecting to GitHub...",
            AutoSize = false,
            ForeColor = Theme.Muted,
            BackColor = Theme.Panel,
            Font = new Font("Segoe UI", 9F),
            UseMnemonic = false,
            Bounds = new Rectangle(22, 54, 456, 42)
        };
        Controls.Add(statusLabel);

        progressBar = new ProgressBar
        {
            Minimum = 0,
            Maximum = 100,
            Value = 0,
            Style = ProgressBarStyle.Continuous,
            Bounds = new Rectangle(22, 106, 456, 18)
        };
        Controls.Add(progressBar);

        closeButton = new Button
        {
            Text = "Close",
            Bounds = new Rectangle(398, 144, 80, 32),
            BackColor = Theme.Raised,
            ForeColor = Theme.Text,
            FlatStyle = FlatStyle.Flat,
            Visible = false,
            AccessibleName = "Close update dialog"
        };
        closeButton.FlatAppearance.BorderColor = Theme.Line;
        MainForm.AddFocusCue(closeButton);
        MainForm.MakeRounded(closeButton, 10);
        closeButton.Click += (_, _) => Close();
        Controls.Add(closeButton);

        FormClosing += (_, e) =>
        {
            if (!finished) e.Cancel = true;
        };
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
