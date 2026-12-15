using System;
using System.IO;
using System.Reflection;
using System.Windows.Forms;

[assembly: AssemblyTitle("Nias Workshop 3D Printing Filament & Supplies")]
[assembly: AssemblyDescription("3D printing filament, nozzle and shopping inventory")]
[assembly: AssemblyCompany("Nias Workshop")]
[assembly: AssemblyProduct("NiasWorkshop")]
[assembly: AssemblyVersion("1.1.0.0")]
[assembly: AssemblyFileVersion("1.1.0.0")]
[assembly: AssemblyInformationalVersion("1.1.0")]

namespace NiasWorkshop;

internal static class Program
{
    [STAThread]
    private static void Main()
    {
        Application.EnableVisualStyles();
        Application.SetCompatibleTextRenderingDefault(false);
        Application.Run(new MainForm());
    }
}

internal static class AppInfo
{
    public const string ProductName = "Nias Workshop 3D Printing Filament & Supplies";
    public const string TargetFramework = ".NET Framework 4.8";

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
            var path = Application.ExecutablePath;
            if (string.IsNullOrWhiteSpace(path)) path = Assembly.GetExecutingAssembly().Location;
            if (string.IsNullOrWhiteSpace(path) || !File.Exists(path)) return "unknown";
            return File.GetLastWriteTime(path).ToString("yyyy-MM-dd HH:mm");
        }
        catch (Exception)
        {
            return "unknown";
        }
    }

    public static string RuntimeText() => $"{TargetFramework} · CLR {Environment.Version}";
}
