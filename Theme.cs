using System;
using System.Drawing;
using System.Windows.Forms;

namespace NiasWorkshop;

// Central palette. Windows high-contrast mode falls back to system colours so the
// app stays readable when the user disables the dark theme at the OS level.
internal static class Theme
{
    public static bool HighContrast => SystemInformation.HighContrast;

    public static Color Ink => HighContrast ? SystemColors.Window : Color.FromArgb(12, 12, 13);
    public static Color Panel => HighContrast ? SystemColors.Control : Color.FromArgb(23, 23, 25);
    public static Color Raised => HighContrast ? SystemColors.ControlLight : Color.FromArgb(39, 39, 42);
    public static Color Line => HighContrast ? SystemColors.ControlDark : Color.FromArgb(58, 58, 62);
    public static Color Text => HighContrast ? SystemColors.WindowText : Color.FromArgb(246, 246, 247);
    public static Color SoftText => HighContrast ? SystemColors.WindowText : Color.FromArgb(200, 200, 205);
    public static Color Muted => HighContrast ? SystemColors.GrayText : Color.FromArgb(157, 157, 163);
    public static Color Accent => HighContrast ? SystemColors.HighlightText : Color.FromArgb(247, 247, 248);
    public static Color Danger => HighContrast ? SystemColors.ControlText : Color.FromArgb(235, 146, 146);
    public static Color Hover => HighContrast ? SystemColors.Highlight : Color.FromArgb(52, 52, 56);
    public static Color Disabled => HighContrast ? SystemColors.GrayText : Color.FromArgb(105, 105, 112);
    public static Color FieldLabel => HighContrast ? SystemColors.WindowText : Color.FromArgb(175, 190, 181);
    public static Color ProgressMid => HighContrast ? SystemColors.ControlText : Color.FromArgb(235, 190, 120);
}

internal static class DpiScale
{
    public static float Factor(int deviceDpi) => Math.Max(1f, deviceDpi / 96f);

    public static int Apply(int value, int deviceDpi) =>
        Math.Max(1, (int)Math.Round(value * Factor(deviceDpi)));
}
