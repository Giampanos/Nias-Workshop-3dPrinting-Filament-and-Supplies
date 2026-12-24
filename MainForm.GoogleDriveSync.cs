using System;
using System.IO;
using System.Threading.Tasks;
using System.Windows.Forms;

namespace NiasWorkshop;

public sealed partial class MainForm
{
    private GoogleDriveSyncSettings googleDriveSync = SettingsStore.LoadGoogleDriveSync();
    private readonly GoogleDriveSyncService googleDriveSyncService = new();
    private readonly System.Windows.Forms.Timer googleDriveAutoPushTimer = new() { Interval = 2000 };
    private readonly System.Windows.Forms.Timer googleDriveAutoPullTimer = new() { Interval = 1500 };
    private GoogleDriveSyncForm? googleDriveSyncForm;
    private bool googleDriveSyncBusy;
    private bool suppressGoogleDriveAutoPush;
    private bool googleDriveSyncDisposed;
    private DateTimeOffset? lastLocalChangeUtc;
    private string googleDriveSyncMessage = "Choose Auto-detect & Enable, or Choose file... to connect a Google Drive sync file.";
    private bool googleDriveSyncMessageIsError;

    private bool GoogleDriveAutoSyncActive =>
        !smokeTest && googleDriveSync.Enabled && googleDriveSync.AutoSync &&
        !string.IsNullOrWhiteSpace(googleDriveSync.SyncFilePath);

    private void SetupGoogleDriveSync()
    {
        googleDriveAutoPushTimer.Tick += async (_, _) =>
        {
            googleDriveAutoPushTimer.Stop();
            if (smokeTest || !GoogleDriveAutoSyncActive) return;
            if (googleDriveSyncBusy)
            {
                googleDriveAutoPushTimer.Start();
                return;
            }
            await RunPushAsync();
        };
        googleDriveAutoPullTimer.Tick += async (_, _) =>
        {
            googleDriveAutoPullTimer.Stop();
            if (smokeTest || !GoogleDriveAutoSyncActive) return;
            if (googleDriveSyncBusy)
            {
                googleDriveAutoPullTimer.Start();
                return;
            }
            await RunAutoPullAsync();
        };
        googleDriveSyncService.RemoteFileChanged += OnGoogleDriveRemoteFileChanged;
        googleDriveSyncService.WatcherError += OnGoogleDriveWatcherError;
    }

    private async void StartGoogleDriveSync()
    {
        if (smokeTest) return;
        ConfigureGoogleDriveWatcher();
        UpdateSyncUi();
        if (!googleDriveSync.Enabled) return;
        if (string.IsNullOrWhiteSpace(googleDriveSync.SyncFilePath))
        {
            SetSyncStatus("Choose a Google Drive sync file to enable sync.", true, false);
            return;
        }
        await RunSmartSyncAsync();
    }

    private void ConfigureGoogleDriveWatcher()
    {
        if (smokeTest || !GoogleDriveAutoSyncActive)
        {
            googleDriveSyncService.ConfigureWatcher(null);
            return;
        }
        googleDriveSyncService.ConfigureWatcher(googleDriveSync.SyncFilePath);
    }

    private void OnGoogleDriveRemoteFileChanged()
    {
        if (smokeTest || !GoogleDriveAutoSyncActive) return;
        PostToUi(() =>
        {
            if (smokeTest || !GoogleDriveAutoSyncActive || googleDriveSyncDisposed) return;
            googleDriveAutoPullTimer.Stop();
            googleDriveAutoPullTimer.Interval = 1500;
            googleDriveAutoPullTimer.Start();
        });
    }

    private void OnGoogleDriveWatcherError(Exception ex)
    {
        PostToUi(() => SetSyncStatus("Google Drive watcher error: " + ex.Message, true, true));
    }

    private void PostToUi(Action action)
    {
        if (IsDisposed || Disposing || !IsHandleCreated) return;
        try
        {
            if (InvokeRequired) BeginInvoke(action);
            else action();
        }
        catch (Exception ex) when (ex is InvalidOperationException || ex is ObjectDisposedException)
        {
        }
    }

    private void ScheduleGoogleDriveAutoPush()
    {
        if (smokeTest || !GoogleDriveAutoSyncActive) return;
        googleDriveAutoPushTimer.Stop();
        googleDriveAutoPushTimer.Interval = 2000;
        googleDriveAutoPushTimer.Start();
    }

    private void OpenGoogleDriveSync()
    {
        if (googleDriveSyncForm is not null && !googleDriveSyncForm.IsDisposed)
        {
            googleDriveSyncForm.Activate();
            return;
        }
        var form = new GoogleDriveSyncForm(googleDriveSync, googleDriveSyncMessage, googleDriveSyncMessageIsError);
        googleDriveSyncForm = form;
        form.AutoDetectRequested += async () => await AutoDetectAndEnableAsync();
        form.ChooseFileRequested += async () => await ChooseSyncFileAsync();
        form.SyncNowRequested += async () => await SyncNowAsync();
        form.PullRequested += async () => await RunPullAsync();
        form.PushRequested += async () => await RunPushAsync();
        form.DisconnectRequested += DisconnectGoogleDriveSync;
        form.AutoSyncChanged += async enabled => await SetAutoSyncAsync(enabled);
        form.FormClosed += (_, _) =>
        {
            if (ReferenceEquals(googleDriveSyncForm, form)) googleDriveSyncForm = null;
        };
        form.ShowDialog(this);
    }

    private void UpdateSyncUi()
    {
        if (googleDriveSyncForm is not null && !googleDriveSyncForm.IsDisposed)
            googleDriveSyncForm.UpdateState(googleDriveSync, googleDriveSyncBusy, googleDriveSyncMessage, googleDriveSyncMessageIsError);
        if (!smokeTest && mainTabs.SelectedTab == backupSyncPage)
        {
            dirtyPages.Remove(backupSyncPage);
            PopulateBackupSyncCards();
        }
    }

    private void SetSyncStatus(string message, bool isError, bool showInFooter)
    {
        googleDriveSyncMessage = message;
        googleDriveSyncMessageIsError = isError;
        if (IsDisposed || Disposing) return;
        UpdateSyncUi();
        if (!showInFooter) return;
        status.ForeColor = isError ? Theme.Danger : muted;
        status.Text = "●  GOOGLE DRIVE SYNC: " + message;
    }

    private void ApplySyncResult(GoogleDriveSyncResult result)
    {
        if (result.Success && result.Kind != GoogleDriveSyncResultKind.None && result.LastSyncedUtc.HasValue)
        {
            googleDriveSync.LastSyncedUtc = result.LastSyncedUtc.Value;
            SettingsStore.SaveGoogleDriveSync(googleDriveSync);
        }
        var message = result.Message;
        if (result.Success && result.LastSyncedUtc.HasValue && result.Kind != GoogleDriveSyncResultKind.None)
            message += " Last synced " + result.LastSyncedUtc.Value.ToLocalTime().ToString("HH:mm:ss") + ".";
        SetSyncStatus(message, result.Kind == GoogleDriveSyncResultKind.Error, true);
    }

    private async Task AutoDetectAndEnableAsync()
    {
        if (googleDriveSyncBusy) return;
        if (!GoogleDriveSyncDiscovery.TryAutoDetect(out var path, out var error) || string.IsNullOrWhiteSpace(path))
        {
            SetSyncStatus(error ?? "Google Drive for Desktop was not found.", true, true);
            return;
        }
        googleDriveSync.SyncFilePath = path!;
        googleDriveSync.Enabled = true;
        SettingsStore.SaveGoogleDriveSync(googleDriveSync);
        ConfigureGoogleDriveWatcher();
        UpdateSyncUi();
        await RunSmartSyncAsync();
    }

    private async Task ChooseSyncFileAsync()
    {
        if (googleDriveSyncBusy) return;
        var initialDirectory = ResolveInitialSyncDirectory();
        using var dialog = new SaveFileDialog
        {
            Title = "Choose Google Drive sync file",
            Filter = "Google Drive sync (*.json)|*.json|All files (*.*)|*.*",
            DefaultExt = "json",
            AddExtension = true,
            OverwritePrompt = false,
            FileName = !string.IsNullOrWhiteSpace(googleDriveSync.SyncFilePath)
                ? Path.GetFileName(googleDriveSync.SyncFilePath)
                : GoogleDriveSyncDiscovery.SyncFileName,
            InitialDirectory = initialDirectory
        };
        if (dialog.ShowDialog(this) != DialogResult.OK) return;
        string fullPath;
        try
        {
            fullPath = GoogleDriveSyncDiscovery.PrepareManualSyncPath(dialog.FileName);
        }
        catch (Exception ex) when (ex is IOException || ex is UnauthorizedAccessException ||
                                   ex is ArgumentException || ex is NotSupportedException)
        {
            SetSyncStatus("Could not use that sync file path. " + ex.Message, true, true);
            return;
        }
        googleDriveSync.SyncFilePath = fullPath;
        googleDriveSync.Enabled = true;
        SettingsStore.SaveGoogleDriveSync(googleDriveSync);
        ConfigureGoogleDriveWatcher();
        UpdateSyncUi();
        await RunSmartSyncAsync();
    }

    private string ResolveInitialSyncDirectory()
    {
        try
        {
            var current = googleDriveSync.SyncFilePath;
            if (!string.IsNullOrWhiteSpace(current))
            {
                var directory = Path.GetDirectoryName(current);
                if (!string.IsNullOrWhiteSpace(directory) && Directory.Exists(directory)) return directory!;
            }
            var roots = GoogleDriveSyncDiscovery.CandidateMyDriveRoots();
            if (roots.Count > 0) return roots[0];
        }
        catch (Exception ex) when (ex is IOException || ex is ArgumentException || ex is UnauthorizedAccessException)
        {
        }
        var desktop = Environment.GetFolderPath(Environment.SpecialFolder.DesktopDirectory);
        return !string.IsNullOrWhiteSpace(desktop)
            ? desktop
            : Environment.GetFolderPath(Environment.SpecialFolder.MyDocuments);
    }

    private async Task SyncNowAsync()
    {
        if (googleDriveSyncBusy) return;
        if (!googleDriveSync.Enabled || string.IsNullOrWhiteSpace(googleDriveSync.SyncFilePath))
        {
            SetSyncStatus("Choose or auto-detect a sync file first.", true, true);
            return;
        }
        await RunSmartSyncAsync();
    }

    private async Task RunSmartSyncAsync()
    {
        if (googleDriveSyncBusy) return;
        if (string.IsNullOrWhiteSpace(googleDriveSync.SyncFilePath))
        {
            SetSyncStatus("No Google Drive sync file is configured.", true, true);
            return;
        }
        googleDriveSyncBusy = true;
        UpdateSyncUi();
        try
        {
            var result = await googleDriveSyncService.SmartSyncAsync(
                googleDriveSync.SyncFilePath,
                () => EmbeddedStore.Clone(data),
                () => googleDriveSync.LastSyncedUtc,
                () => lastLocalChangeUtc,
                ApplyRemoteSyncImportAsync);
            ApplySyncResult(result);
        }
        catch (Exception ex)
        {
            SetSyncStatus("Google Drive sync failed. " + ex.Message, true, true);
        }
        finally
        {
            googleDriveSyncBusy = false;
            UpdateSyncUi();
        }
    }

    private async Task RunPushAsync()
    {
        if (googleDriveSyncBusy) return;
        if (string.IsNullOrWhiteSpace(googleDriveSync.SyncFilePath))
        {
            SetSyncStatus("No Google Drive sync file is configured.", true, true);
            return;
        }
        googleDriveSyncBusy = true;
        UpdateSyncUi();
        try
        {
            var result = await googleDriveSyncService.PushNowAsync(
                googleDriveSync.SyncFilePath,
                () => EmbeddedStore.Clone(data));
            ApplySyncResult(result);
        }
        catch (Exception ex)
        {
            SetSyncStatus("Google Drive push failed. " + ex.Message, true, true);
        }
        finally
        {
            googleDriveSyncBusy = false;
            UpdateSyncUi();
        }
    }

    private async Task RunPullAsync()
    {
        if (googleDriveSyncBusy) return;
        if (string.IsNullOrWhiteSpace(googleDriveSync.SyncFilePath))
        {
            SetSyncStatus("No Google Drive sync file is configured.", true, true);
            return;
        }
        googleDriveSyncBusy = true;
        UpdateSyncUi();
        try
        {
            var result = await googleDriveSyncService.PullNowAsync(
                googleDriveSync.SyncFilePath,
                ApplyRemoteSyncImportAsync);
            ApplySyncResult(result);
        }
        catch (Exception ex)
        {
            SetSyncStatus("Google Drive pull failed. " + ex.Message, true, true);
        }
        finally
        {
            googleDriveSyncBusy = false;
            UpdateSyncUi();
        }
    }

    private async Task RunAutoPullAsync()
    {
        if (googleDriveSyncBusy || !GoogleDriveAutoSyncActive) return;
        googleDriveSyncBusy = true;
        UpdateSyncUi();
        try
        {
            var result = await googleDriveSyncService.PullIfChangedAsync(
                googleDriveSync.SyncFilePath,
                () => googleDriveSync.LastSyncedUtc,
                ApplyRemoteSyncImportAsync);
            if (result.Kind == GoogleDriveSyncResultKind.Pulled || result.Kind == GoogleDriveSyncResultKind.Error)
                ApplySyncResult(result);
        }
        catch (Exception ex)
        {
            SetSyncStatus("Google Drive auto-pull failed. " + ex.Message, true, true);
        }
        finally
        {
            googleDriveSyncBusy = false;
            UpdateSyncUi();
        }
    }

    private async Task SetAutoSyncAsync(bool enabled)
    {
        googleDriveSync.AutoSync = enabled;
        SettingsStore.SaveGoogleDriveSync(googleDriveSync);
        googleDriveAutoPushTimer.Stop();
        googleDriveAutoPullTimer.Stop();
        ConfigureGoogleDriveWatcher();
        UpdateSyncUi();
        if (enabled && googleDriveSync.Enabled && !string.IsNullOrWhiteSpace(googleDriveSync.SyncFilePath))
        {
            await RunSmartSyncAsync();
            return;
        }
        SetSyncStatus(enabled
            ? "Auto-sync is on."
            : "Auto-sync is off. Use Sync now, Pull from Drive or Push to Drive manually.", false, false);
    }

    private void DisconnectGoogleDriveSync()
    {
        googleDriveAutoPushTimer.Stop();
        googleDriveAutoPullTimer.Stop();
        googleDriveSync = new GoogleDriveSyncSettings();
        SettingsStore.ClearGoogleDriveSync();
        googleDriveSyncService.ConfigureWatcher(null);
        SetSyncStatus("Disconnected. The Google Drive JSON file was left untouched.", false, true);
    }

    private Task<bool> ApplyRemoteSyncImportAsync(InventoryData imported)
    {
        if (!InvokeRequired) return Task.FromResult(ApplyRemoteSyncImport(imported));
        var completion = new TaskCompletionSource<bool>();
        try
        {
            BeginInvoke((Action)(() =>
            {
                try
                {
                    completion.SetResult(ApplyRemoteSyncImport(imported));
                }
                catch (Exception ex)
                {
                    completion.SetException(ex);
                }
            }));
        }
        catch (Exception ex) when (ex is InvalidOperationException || ex is ObjectDisposedException)
        {
            completion.SetException(ex);
        }
        return completion.Task;
    }

    private bool ApplyRemoteSyncImport(InventoryData imported)
    {
        googleDriveAutoPushTimer.Stop();
        PushUndo("Google Drive sync");
        var previous = data;
        var previousLocalChange = lastLocalChangeUtc;
        suppressGoogleDriveAutoPush = true;
        try
        {
            data = imported;
            if (!SaveDataOnly())
            {
                data = previous;
                lastLocalChangeUtc = previousLocalChange;
                if (undoStack.Count > 0) undoStack.RemoveAt(undoStack.Count - 1);
                UpdateUndoButton();
                return false;
            }
            UpdateUndoButton();
            RefreshViews();
            return true;
        }
        finally
        {
            suppressGoogleDriveAutoPush = false;
        }
    }

    private void DisposeGoogleDriveSync()
    {
        if (googleDriveSyncDisposed) return;
        googleDriveSyncDisposed = true;
        googleDriveAutoPushTimer.Stop();
        googleDriveAutoPushTimer.Dispose();
        googleDriveAutoPullTimer.Stop();
        googleDriveAutoPullTimer.Dispose();
        googleDriveSyncService.RemoteFileChanged -= OnGoogleDriveRemoteFileChanged;
        googleDriveSyncService.WatcherError -= OnGoogleDriveWatcherError;
        googleDriveSyncService.Dispose();
    }
}
