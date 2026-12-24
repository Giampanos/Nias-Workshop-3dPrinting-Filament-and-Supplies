using System;
using System.Globalization;
using System.IO;
using System.Reflection;
using System.Security.Cryptography;
using System.Text;
using System.Threading;
using System.Windows.Forms;

[assembly: AssemblyTitle("Nias Workshop 3D Printing Filament & Supplies")]
[assembly: AssemblyDescription("3D printing filament, SLA resin, nozzle and shopping inventory")]
[assembly: AssemblyCompany("Nias Workshop")]
[assembly: AssemblyProduct("NiasWorkshop")]
[assembly: AssemblyVersion("1.6.1.0")]
[assembly: AssemblyFileVersion("1.6.1.0")]
[assembly: AssemblyInformationalVersion("1.6.1")]

namespace NiasWorkshop;

internal static class Program
{
    private static Mutex? instanceMutex;

    [STAThread]
    private static int Main(string[] args)
    {
        var smokeTest = false;
        var skipUpdateCheck = false;
        var applyUpdate = false;
        var applyTarget = "";
        var applyPid = 0;
        for (var i = 0; i < args.Length; i++)
        {
            var argument = args[i] ?? "";
            if (string.Equals(argument, "--smoke-test", StringComparison.OrdinalIgnoreCase))
            {
                smokeTest = true;
            }
            else if (string.Equals(argument, "--no-update-check", StringComparison.OrdinalIgnoreCase))
            {
                skipUpdateCheck = true;
            }
            else if (string.Equals(argument, "--apply-update", StringComparison.OrdinalIgnoreCase))
            {
                applyUpdate = true;
                if (i + 2 < args.Length)
                {
                    applyTarget = args[i + 1] ?? "";
                    int.TryParse(args[i + 2], NumberStyles.Integer, CultureInfo.InvariantCulture, out applyPid);
                    i += 2;
                }
            }
        }

        if (applyUpdate)
        {
            var applied = false;
            try
            {
                applied = UpdateInstaller.ApplyUpdate(applyTarget, applyPid);
            }
            catch
            {
            }
            if (!applied)
            {
                MessageBox.Show(
                    "The update could not be installed automatically.\n\n" +
                    "Download the latest version from the GitHub releases page and replace this file manually:\n" +
                    AppInfo.ReleasesUrl,
                    "Nias Workshop update", MessageBoxButtons.OK, MessageBoxIcon.Warning);
                return 1;
            }
            return 0;
        }

        instanceMutex = AcquireInstanceMutex();
        if (instanceMutex is null)
        {
            MessageBox.Show(
                "Nias Workshop is already running from this location.\n\n" +
                "Close the other window first. Running two copies of the same EXE at once could overwrite each other’s inventory.",
                "Nias Workshop already running", MessageBoxButtons.OK, MessageBoxIcon.Information);
            return 0;
        }

        Application.SetUnhandledExceptionMode(UnhandledExceptionMode.CatchException);
        Application.ThreadException += (_, e) => Diagnostics.Report(e.Exception);
        AppDomain.CurrentDomain.UnhandledException += (_, e) => Diagnostics.Report(e.ExceptionObject as Exception);
        Application.EnableVisualStyles();
        Application.SetCompatibleTextRenderingDefault(false);
        UpdateInstaller.CleanupOldDownloads();
        try
        {
            Application.Run(new MainForm(smokeTest, skipUpdateCheck));
        }
        finally
        {
            try
            {
                instanceMutex.ReleaseMutex();
            }
            catch (ApplicationException)
            {
            }
            instanceMutex.Dispose();
            instanceMutex = null;
        }
        return 0;
    }

    private static Mutex? AcquireInstanceMutex()
    {
        var path = (Application.ExecutablePath ?? "").ToLowerInvariant();
        using var sha = SHA256.Create();
        var hash = BitConverter.ToString(sha.ComputeHash(Encoding.UTF8.GetBytes(path))).Replace("-", "");
        var mutex = new Mutex(true, @"Local\NiasWorkshop-" + hash.Substring(0, 16), out var createdNew);
        if (createdNew) return mutex;
        mutex.Dispose();
        return null;
    }
}

internal static class AppInfo
{
    public const string ProductName = "Nias Workshop 3D Printing Filament & Supplies";
    public const string TargetFramework = ".NET Framework 4.8";
    public const string RepositoryUrl = "https://github.com/Giampanos/Nias-Workshop-3dPrinting-Filament-and-Supplies";
    public const string ApiRepositoryUrl = "https://api.github.com/repos/Giampanos/Nias-Workshop-3dPrinting-Filament-and-Supplies";
    public const string ReleasesUrl = RepositoryUrl + "/releases";
    public const string LatestReleaseApiUrl = ApiRepositoryUrl + "/releases/latest";
    public const string LatestDownloadUrl = RepositoryUrl + "/releases/latest/download/Nias.Workshop.3dPrinting.Filament.and.Supplies.exe";

    public static string ExePath => Application.ExecutablePath;

    public static string ReleaseVersion()
    {
        var assembly = Assembly.GetExecutingAssembly();
        var informational = assembly.GetCustomAttribute<AssemblyInformationalVersionAttribute>()?.InformationalVersion?.Trim();
        if (!string.IsNullOrWhiteSpace(informational)) return informational!;
        return assembly.GetName().Version?.ToString(3) ?? "0.0.0";
    }

    public static string VersionText()
    {
        var assembly = Assembly.GetExecutingAssembly();
        var version = assembly.GetName().Version?.ToString() ?? "unknown";
        var informational = assembly.GetCustomAttribute<AssemblyInformationalVersionAttribute>()?.InformationalVersion;
        return string.IsNullOrWhiteSpace(informational) ? version : $"{version} ({informational})";
    }

    public static string BuildDateText()
    {
        try
        {
            var path = ExePath;
            if (string.IsNullOrWhiteSpace(path)) path = Assembly.GetExecutingAssembly().Location;
            if (string.IsNullOrWhiteSpace(path) || !File.Exists(path)) return "unknown";
            return File.GetLastWriteTime(path).ToString("yyyy-MM-dd HH:mm");
        }
        catch (Exception)
        {
            return "unknown";
        }
    }

    public static string FileSha256()
    {
        try
        {
            var path = ExePath;
            return string.IsNullOrWhiteSpace(path) || !File.Exists(path) ? "unavailable" : Diagnostics.Sha256File(path);
        }
        catch (Exception ex) when (ex is IOException || ex is UnauthorizedAccessException || ex is ArgumentException)
        {
            return "unavailable";
        }
    }

    public static string RuntimeText() => $"{TargetFramework} · CLR {Environment.Version}";
}
