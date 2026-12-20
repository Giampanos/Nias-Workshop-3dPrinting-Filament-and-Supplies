using System;
using System.Collections.Generic;
using System.Drawing;
using System.IO;
using System.Runtime.InteropServices;
using System.Windows.Forms;

namespace NiasWorkshop;

// Applies the embedded multi-resolution app icon and a black Windows title bar.
// High-contrast mode keeps the system title-bar colours.
internal static class WindowAppearance
{
    private const string IconResourceName = "NiasWorkshop.filament.ico";
    private const int WmSetIcon = 0x0080;
    private const int IconSmall = 0;
    private const int DwmwaUseImmersiveDarkModeBefore20H1 = 19;
    private const int DwmwaUseImmersiveDarkMode = 20;
    private const int DwmwaBorderColor = 34;
    private const int DwmwaCaptionColor = 35;
    private const int DwmwaTextColor = 36;

    private static readonly Dictionary<int, Icon> IconCache = new();

    [DllImport("dwmapi.dll")]
    private static extern int DwmSetWindowAttribute(IntPtr hwnd, int attribute, ref int value, int size);

    [DllImport("user32.dll")]
    private static extern IntPtr SendMessageW(IntPtr hwnd, int message, IntPtr wParam, IntPtr lParam);

    public static void Attach(Form form)
    {
        if (form is null) return;
        form.Icon = LoadIcon(32);
        form.HandleCreated += (_, _) => Apply(form);
        form.Shown += (_, _) => Apply(form);
        if (form.IsHandleCreated) Apply(form);
    }

    private static void Apply(Form form)
    {
        if (form.IsDisposed || !form.IsHandleCreated) return;
        ApplyIcon(form);
        ApplyTitleBar(form);
    }

    private static void ApplyIcon(Form form)
    {
        try
        {
            var scale = Math.Max(1f, form.DeviceDpi / 96f);
            var smallSize = (int)Math.Round(16 * scale);
            var largeSize = (int)Math.Round(32 * scale);
            var large = LoadIcon(largeSize);
            var small = LoadIcon(smallSize);
            form.Icon = large;
            // WinForms uses one icon for both slots; send the crisp small frame
            // separately so the title-bar icon is not a downscaled large frame.
            SendMessageW(form.Handle, WmSetIcon, (IntPtr)IconSmall, small.Handle);
        }
        catch (Exception ex) when (ex is ArgumentException || ex is ExternalException || ex is InvalidOperationException)
        {
        }
    }

    private static Icon LoadIcon(int size)
    {
        if (IconCache.TryGetValue(size, out var cached)) return cached;
        Icon? icon = null;
        try
        {
            using var stream = typeof(WindowAppearance).Assembly.GetManifestResourceStream(IconResourceName);
            if (stream is not null) icon = new Icon(stream, new Size(size, size));
        }
        catch (Exception ex) when (ex is ArgumentException || ex is IOException || ex is InvalidOperationException)
        {
        }
        if (icon is null)
        {
            icon = Icon.ExtractAssociatedIcon(Application.ExecutablePath) ?? SystemIcons.Application;
        }
        IconCache[size] = icon;
        return icon;
    }

    private static void ApplyTitleBar(Form form)
    {
        if (Theme.HighContrast) return;
        try
        {
            // Match the companion diagnostic tool: dark title bar tinted to the
            // sidebar surface with a single-pixel-stroke border and light text.
            var handle = form.Handle;
            var enabled = 1;
            if (DwmSetWindowAttribute(handle, DwmwaUseImmersiveDarkMode, ref enabled, sizeof(int)) != 0)
                DwmSetWindowAttribute(handle, DwmwaUseImmersiveDarkModeBefore20H1, ref enabled, sizeof(int));
            var caption = ColorToColorRef(Theme.Panel);
            var border = ColorToColorRef(Theme.Line);
            var text = ColorToColorRef(Theme.Text);
            DwmSetWindowAttribute(handle, DwmwaCaptionColor, ref caption, sizeof(int));
            DwmSetWindowAttribute(handle, DwmwaBorderColor, ref border, sizeof(int));
            DwmSetWindowAttribute(handle, DwmwaTextColor, ref text, sizeof(int));
        }
        catch (Exception ex) when (ex is DllNotFoundException || ex is EntryPointNotFoundException || ex is ExternalException)
        {
        }
    }

    private static int ColorToColorRef(Color color) => color.R | (color.G << 8) | (color.B << 16);
}
