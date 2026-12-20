using System;
using System.Drawing;
using System.IO;
using System.Security.Cryptography;
using System.Text;
using System.Threading;
using System.Windows.Forms;

namespace NiasWorkshop;

// Fatal-error reporting: a friendly dialog plus a rolling log under
// %LOCALAPPDATA%\NiasWorkshop so a crash can be diagnosed without a debugger.
internal static class Diagnostics
{
    public const int MaxLogBytes = 512 * 1024;
    private static int reporting;

    public static string LogDirectory =>
        Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData), "NiasWorkshop");

    public static string LogPath => Path.Combine(LogDirectory, "error.log");

    public static string Format(Exception? exception, DateTime utc)
    {
        var report = new StringBuilder();
        report.AppendLine("==================================================");
        report.AppendLine($"Nias Workshop crash report · {utc.ToUniversalTime():yyyy-MM-dd HH:mm:ss} UTC");
        report.AppendLine($"Version: {AppInfo.VersionText()}");
        report.AppendLine($"Runtime: {AppInfo.RuntimeText()}");
        report.AppendLine($"EXE: {AppInfo.ExePath}");
        if (exception is null)
        {
            report.AppendLine("No exception object was provided.");
            return report.ToString();
        }
        for (var current = exception; current is not null; current = current.InnerException)
        {
            report.AppendLine($"{current.GetType().FullName}: {current.Message}");
            if (!string.IsNullOrWhiteSpace(current.StackTrace)) report.AppendLine(current.StackTrace);
            if (current.InnerException is not null) report.AppendLine("--- inner exception ---");
        }
        return report.ToString();
    }

    public static string Write(Exception? exception, DateTime? utc = null) =>
        WriteTo(LogPath, exception, utc);

    internal static string WriteTo(string path, Exception? exception, DateTime? utc = null)
    {
        var text = Format(exception, utc ?? DateTime.UtcNow);
        try
        {
            var directory = Path.GetDirectoryName(Path.GetFullPath(path));
            if (!string.IsNullOrWhiteSpace(directory)) Directory.CreateDirectory(directory);
            if (File.Exists(path) && new FileInfo(path).Length > MaxLogBytes)
            {
                var old = path + ".old";
                File.Delete(old);
                File.Move(path, old);
            }
            File.AppendAllText(path, text, new UTF8Encoding(false));
            return path;
        }
        catch (Exception ex) when (ex is IOException || ex is UnauthorizedAccessException || ex is ArgumentException || ex is NotSupportedException)
        {
            return "";
        }
    }

    public static void Report(Exception? exception)
    {
        if (Interlocked.Exchange(ref reporting, 1) == 1) return;
        try
        {
            var path = Write(exception);
            var details = Format(exception, DateTime.UtcNow);
            try
            {
                using var dialog = new ErrorDialog(details, path);
                dialog.ShowDialog();
            }
            catch (Exception)
            {
                MessageBox.Show(
                    "Nias Workshop hit an unexpected error.\n\n" + (exception?.Message ?? "Unknown error.") +
                    (string.IsNullOrWhiteSpace(path) ? "" : "\n\nDetails were written to:\n" + path),
                    "Nias Workshop error", MessageBoxButtons.OK, MessageBoxIcon.Error);
            }
        }
        finally
        {
            Interlocked.Exchange(ref reporting, 0);
        }
    }

    public static string Sha256File(string path)
    {
        using var sha = SHA256.Create();
        using var stream = File.OpenRead(path);
        var hash = sha.ComputeHash(stream);
        var text = new StringBuilder(hash.Length * 2);
        foreach (var value in hash) text.Append(value.ToString("x2"));
        return text.ToString();
    }
}

// Themed fatal-error window so users can copy the report without a debugger.
internal sealed class ErrorDialog : Form
{
    public ErrorDialog(string details, string logPath)
    {
        Text = "Nias Workshop error";
        Width = 680;
        Height = 480;
        MinimumSize = new Size(540, 380);
        StartPosition = FormStartPosition.CenterScreen;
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
            Text = "Nias Workshop hit an unexpected error",
            Dock = DockStyle.Top,
            Height = 44,
            Padding = new Padding(16, 14, 16, 0),
            Font = Theme.DialogHeadingFont,
            ForeColor = Theme.Text,
            BackColor = Theme.Ink,
            UseMnemonic = false
        };
        var summary = new Label
        {
            Text = "Your inventory changes are saved after every action, so recent edits should be safe.\n" +
                   (string.IsNullOrWhiteSpace(logPath) ? "The error log could not be written." : "Details were written to: " + logPath),
            Dock = DockStyle.Top,
            Height = 54,
            Padding = new Padding(16, 4, 16, 0),
            ForeColor = Theme.Muted,
            BackColor = Theme.Ink,
            Font = Theme.RowDetailFont,
            UseMnemonic = false
        };
        var box = new TextBox
        {
            Multiline = true,
            ReadOnly = true,
            ScrollBars = ScrollBars.Both,
            WordWrap = false,
            Dock = DockStyle.Fill,
            Text = details,
            BackColor = Theme.Panel,
            ForeColor = Theme.Text,
            BorderStyle = BorderStyle.FixedSingle,
            Font = new Font("Consolas", 8.5f)
        };
        Theme.EnableDarkTheme(box);
        var body = new Panel { Dock = DockStyle.Fill, Padding = new Padding(16, 8, 16, 8), BackColor = Theme.Ink };
        body.Controls.Add(box);

        var buttons = new FlowLayoutPanel
        {
            Dock = DockStyle.Bottom,
            Height = 56,
            FlowDirection = FlowDirection.RightToLeft,
            Padding = new Padding(12, 12, 12, 10),
            BackColor = Theme.Panel
        };
        buttons.Paint += (_, e) =>
        {
            using var pen = new Pen(Theme.Line);
            e.Graphics.DrawLine(pen, 0, 0, buttons.Width, 0);
        };
        var close = Theme.MakeButton("Close", Theme.Raised, Theme.Text);
        close.AutoSize = false;
        close.DialogResult = DialogResult.Cancel;
        close.Size = new Size(90, 34);
        close.Margin = Padding.Empty;
        close.AccessibleName = "Close error dialog";
        var copy = Theme.MakePrimaryButton("Copy details");
        copy.AutoSize = false;
        copy.Size = new Size(120, 34);
        copy.Margin = new Padding(8, 0, 0, 0);
        copy.AccessibleName = "Copy error details";
        copy.Click += (_, _) =>
        {
            try
            {
                Clipboard.SetText(details);
            }
            catch (Exception ex) when (ex is System.Runtime.InteropServices.ExternalException || ex is ArgumentException)
            {
            }
        };
        MainForm.AddFocusCue(close);
        MainForm.AddFocusCue(copy);
        buttons.Controls.Add(copy);
        buttons.Controls.Add(close);

        Controls.Add(body);
        Controls.Add(summary);
        Controls.Add(heading);
        Controls.Add(buttons);
        AcceptButton = close;
        CancelButton = close;
        DpiLayout.ScaleTree(this, DpiLayout.SystemScale());
    }
}
