using System;
using System.IO;
using System.Reflection;
using System.Security.Cryptography;
using System.Text;
using System.Threading;
using System.Windows.Forms;

[assembly: AssemblyTitle("Nias Workshop 3D Printing Filament & Supplies")]
[assembly: AssemblyDescription("3D printing filament, nozzle and shopping inventory")]
[assembly: AssemblyCompany("Nias Workshop")]
[assembly: AssemblyProduct("NiasWorkshop")]
[assembly: AssemblyVersion("1.3.2.0")]
[assembly: AssemblyFileVersion("1.3.2.0")]
[assembly: AssemblyInformationalVersion("1.3.2")]

namespace NiasWorkshop;

internal static class Program
{
    private static Mutex? instanceMutex;

    [STAThread]
    private static void Main()
    {
        var smokeTest = false;
        foreach (var argument in Environment.GetCommandLineArgs())
        {
            if (string.Equals(argument, "--smoke-test", StringComparison.OrdinalIgnoreCase)) smokeTest = true;
        }
        instanceMutex = AcquireInstanceMutex();
        if (instanceMutex is null)
        {
            MessageBox.Show(
                "Nias Workshop is already running from this location.\n\n" +
                "Close the other window first. Running two copies of the same EXE at once could overwrite each other’s inventory.",
                "Nias Workshop already running", MessageBoxButtons.OK, MessageBoxIcon.Information);
            return;
        }

        Application.SetUnhandledExceptionMode(UnhandledExceptionMode.CatchException);
        Application.ThreadException += (_, e) => Diagnostics.Report(e.Exception);
        AppDomain.CurrentDomain.UnhandledException += (_, e) => Diagnostics.Report(e.ExceptionObject as Exception);
        Application.EnableVisualStyles();
        Application.SetCompatibleTextRenderingDefault(false);
        try
        {
            Application.Run(new MainForm(smokeTest));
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

    public static string ExePath => Application.ExecutablePath;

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
