using System;
using System.Threading.Tasks;
using System.Windows.Forms;

namespace NiasWorkshop;

public sealed partial class MainForm
{
    private bool startupUpdateStarted;

    private void StartStartupUpdateCheck()
    {
        if (startupUpdateStarted) return;
        startupUpdateStarted = true;
        var currentVersion = AppInfo.ReleaseVersion();
        Task.Run(() =>
        {
            UpdateCheckResult result;
            try { result = UpdateChecker.Check(currentVersion); }
            catch { return; }
            if (!string.IsNullOrEmpty(result.Error) || !result.UpdateAvailable) return;
            if (IsDisposed || Disposing || !IsHandleCreated) return;
            try
            {
                BeginInvoke((Action)(() => PromptStartupUpdate(result)));
            }
            catch (ObjectDisposedException) { }
            catch (InvalidOperationException) { }
        });
    }

    private void PromptStartupUpdate(UpdateCheckResult result)
    {
        if (IsDisposed || Disposing) return;
        var answer = MessageBox.Show(this,
            "A new version of Nias Workshop is available.\r\n\r\n" +
            "Latest version: " + result.LatestVersion + "\r\n" +
            "Your version: " + result.CurrentVersion + "\r\n\r\n" +
            "Do you want to download and install it now?\r\n" +
            "The app will restart automatically. Choose No to keep using your current version.",
            "Update available", MessageBoxButtons.YesNo, MessageBoxIcon.Information,
            MessageBoxDefaultButton.Button1);
        if (answer != DialogResult.Yes) return;
        if (DownloadAndApplyUpdate(result)) Close();
    }

    private bool DownloadAndApplyUpdate(UpdateCheckResult result)
    {
        using var dialog = new UpdateProgressDialog(result);
        dialog.ShowDialog(this);
        if (!dialog.Succeeded) return false;
        try
        {
            UpdateInstaller.ApplyUpdateAndRestart(dialog.DownloadedPath, Application.ExecutablePath);
            return true;
        }
        catch
        {
            MessageBox.Show(this,
                "The update was downloaded, but the updater could not start.\r\n\r\n" +
                "Download the latest version from the GitHub releases page:\r\n" + AppInfo.ReleasesUrl,
                "Nias Workshop update", MessageBoxButtons.OK, MessageBoxIcon.Warning);
            return false;
        }
    }
}
