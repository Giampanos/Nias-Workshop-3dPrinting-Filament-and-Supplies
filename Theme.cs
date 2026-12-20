using System;
using System.Collections.Generic;
using System.Drawing;
using System.Runtime.InteropServices;
using System.Windows.Forms;

namespace NiasWorkshop;

// Central palette, cached fonts, and shared control styling. The dark palette
// mirrors the Nias Workshop Diagnostic Tool, while Windows high-contrast mode
// falls back to system colours so the app stays readable when the user
// disables the dark theme at the OS level.
internal static class Theme
{
    [DllImport("uxtheme.dll", CharSet = CharSet.Unicode)]
    private static extern int SetWindowTheme(IntPtr hwnd, string subAppName, string? subIdList);

    public static bool HighContrast => SystemInformation.HighContrast;

    // Surfaces (Bg / Surface / Card / Stroke in the companion diagnostic tool).
    public static Color Ink => HighContrast ? SystemColors.Window : Color.FromArgb(5, 6, 7);
    public static Color Panel => HighContrast ? SystemColors.Control : Color.FromArgb(14, 16, 19);
    public static Color Raised => HighContrast ? SystemColors.ControlLight : Color.FromArgb(24, 27, 32);
    public static Color Line => HighContrast ? SystemColors.ControlDark : Color.FromArgb(37, 41, 47);

    // Text.
    public static Color Text => HighContrast ? SystemColors.WindowText : Color.FromArgb(244, 246, 248);
    public static Color SoftText => HighContrast ? SystemColors.WindowText : Color.FromArgb(196, 202, 210);
    public static Color Muted => HighContrast ? SystemColors.GrayText : Color.FromArgb(160, 167, 176);
    public static Color Subtle => HighContrast ? SystemColors.GrayText : Color.FromArgb(105, 113, 124);
    public static Color FieldLabel => HighContrast ? SystemColors.WindowText : Color.FromArgb(196, 202, 210);
    public static Color Disabled => HighContrast ? SystemColors.GrayText : Color.FromArgb(105, 113, 124);

    // Accents.
    public static Color Accent => HighContrast ? SystemColors.HighlightText : Color.FromArgb(89, 226, 189);
    public static Color OnAccent => HighContrast ? Ink : Color.FromArgb(7, 21, 16);
    public static Color AccentHover => HighContrast ? SystemColors.Highlight : Color.FromArgb(126, 238, 209);
    public static Color AccentPressed => HighContrast ? SystemColors.Highlight : Color.FromArgb(72, 202, 168);
    public static Color ProgressMid => HighContrast ? SystemColors.ControlText : Color.FromArgb(245, 189, 88);
    public static Color Amber => ProgressMid;
    public static Color Danger => HighContrast ? SystemColors.ControlText : Color.FromArgb(255, 119, 119);

    // States.
    public static Color SelectedBg => HighContrast ? SystemColors.Highlight : Color.FromArgb(23, 33, 30);
    public static Color Hover => HighContrast ? SystemColors.Highlight : Color.FromArgb(37, 42, 49);
    public static Color Pressed => HighContrast ? SystemColors.Highlight : Color.FromArgb(47, 55, 62);
    public static Color Track => HighContrast ? SystemColors.ControlDark : Color.FromArgb(37, 42, 49);
    public static Color BannerBg => HighContrast ? SystemColors.Control : Color.FromArgb(38, 32, 18);
    public static Color DangerBg => HighContrast ? SystemColors.Control : Color.FromArgb(44, 24, 26);

    // Cached fonts shared by every window (Segoe UI family, as in the reference).
    public static readonly Font BodyFont = new("Segoe UI", 9F);
    public static readonly Font SmallFont = new("Segoe UI", 8F);
    public static readonly Font SmallSemiboldFont = new("Segoe UI Semibold", 8F);
    public static readonly Font ButtonFont = new("Segoe UI Semibold", 8.5F);
    public static readonly Font SectionFont = new("Segoe UI Semibold", 9F);
    public static readonly Font RowTitleFont = new("Segoe UI Semibold", 9F);
    public static readonly Font RowDetailFont = new("Segoe UI", 8.5F);
    public static readonly Font FooterFont = new("Segoe UI Semibold", 7.5F);
    public static readonly Font PageTitleFont = new("Segoe UI Semibold", 23F);
    public static readonly Font DialogTitleFont = new("Segoe UI Semibold", 15F);
    public static readonly Font DialogHeadingFont = new("Segoe UI Semibold", 11F);
    public static readonly Font AboutTitleFont = new("Segoe UI Semibold", 20F);

    // Flat rectangular button in the reference style: single-pixel stroke,
    // dark hover, no rounded region.
    public static Button MakeButton(string text, Color background, Color foreground)
    {
        var button = new Button
        {
            Text = text,
            BackColor = background,
            ForeColor = foreground,
            FlatStyle = FlatStyle.Flat,
            UseVisualStyleBackColor = false,
            UseMnemonic = false,
            Font = ButtonFont,
            Cursor = Cursors.Hand
        };
        button.FlatAppearance.BorderColor = Line;
        button.FlatAppearance.BorderSize = 1;
        button.FlatAppearance.MouseOverBackColor = Hover;
        button.FlatAppearance.MouseDownBackColor = Pressed;
        return button;
    }

    // Accent-filled primary action (e.g. Add filament / Export history CSV).
    public static Button MakePrimaryButton(string text, EventHandler? click = null)
    {
        var button = MakeButton(text, Accent, OnAccent);
        button.FlatAppearance.BorderSize = 0;
        button.FlatAppearance.MouseOverBackColor = AccentHover;
        button.FlatAppearance.MouseDownBackColor = AccentPressed;
        if (click is not null) button.Click += click;
        return button;
    }

    public static void ClearSelection(ComboBox? combo)
    {
        if (combo is null) return;
        combo.SelectionStart = combo.Text?.Length ?? 0;
        combo.SelectionLength = 0;
    }

    // Asks the Explorer visual style to draw scrollbars, combo boxes and lists
    // with their dark variants on Windows 10/11. Safe to call on any control.
    public static void EnableDarkTheme(Control? control)
    {
        if (control is null) return;
        control.HandleCreated += (_, _) => ApplyExplorerTheme(control);
        if (control.IsHandleCreated) ApplyExplorerTheme(control);
        // Composite controls (numeric spinners, rich text boxes, list views)
        // host native child windows. Their handles are created later and are
        // not covered by the parent's own HandleCreated event.
        if (control is NumericUpDown || control is TextBoxBase || control is ListView)
        {
            foreach (Control child in control.Controls)
            {
                var nested = child;
                nested.HandleCreated += (_, _) => ApplyExplorerTheme(nested);
                if (nested.IsHandleCreated) ApplyExplorerTheme(nested);
            }
        }
    }

    // Combo box drawn with the dark palette instead of the white system button.
    // Text, chevron and border are painted in WM_PAINT; the drop-down list is
    // owner-drawn so items also use the reference palette.
    internal sealed class DarkComboBox : ComboBox
    {
        private const int WmPaint = 0x000F;
        private const int WmEraseBkgnd = 0x0014;
        private const int WmCtlColorListBox = 0x0134;

        [StructLayout(LayoutKind.Sequential)]
        private struct PaintStruct
        {
            public IntPtr Hdc;
            public bool Erase;
            public NativeRect RcPaint;
            public bool Restore;
            public bool IncUpdate;
            [MarshalAs(UnmanagedType.ByValArray, SizeConst = 32)]
            public byte[] Reserved;
        }

        [StructLayout(LayoutKind.Sequential)]
        private struct NativeRect
        {
            public int Left, Top, Right, Bottom;
        }

        [DllImport("user32.dll")]
        private static extern IntPtr BeginPaint(IntPtr hwnd, out PaintStruct paint);
        [DllImport("user32.dll")]
        private static extern bool EndPaint(IntPtr hwnd, ref PaintStruct paint);

        public DarkComboBox()
        {
            DropDownStyle = ComboBoxStyle.DropDownList;
            FlatStyle = FlatStyle.Flat;
            DrawMode = DrawMode.OwnerDrawFixed;
            BackColor = Theme.Panel;
            ForeColor = Theme.Text;
            Font = Theme.BodyFont;
            Theme.EnableDarkTheme(this);
        }

        protected override void OnHandleCreated(EventArgs e)
        {
            base.OnHandleCreated(e);
            if (DropDownStyle == ComboBoxStyle.DropDown)
            {
                // Selecting an item before the handle exists leaves all text
                // selected once the native edit child is created.
                BeginInvoke(new Action(() =>
                {
                    if (!IsDisposed) ClearSelection();
                }));
            }
        }

        internal void ClearSelection() => Theme.ClearSelection(this);

        protected override void OnDrawItem(DrawItemEventArgs e)
        {
            if (e.Index < 0 || e.Index >= Items.Count) return;
            var selected = (e.State & DrawItemState.Selected) == DrawItemState.Selected;
            var background = selected ? Theme.SelectedBg : Theme.Panel;
            using (var brush = new SolidBrush(background))
                e.Graphics.FillRectangle(brush, e.Bounds);
            var color = selected && !Theme.HighContrast ? Theme.Accent : Theme.Text;
            var flags = TextFormatFlags.Left | TextFormatFlags.VerticalCenter | TextFormatFlags.EndEllipsis | TextFormatFlags.NoPrefix;
            Rectangle bounds = e.Bounds;
            bounds.X += ComboScale(e.Graphics) * 8;
            bounds.Width = Math.Max(1, bounds.Width - ComboScale(e.Graphics) * 12);
            TextRenderer.DrawText(e.Graphics, GetItemText(Items[e.Index]), Font, bounds, color, flags);
        }

        protected override void OnGotFocus(EventArgs e) { base.OnGotFocus(e); Invalidate(); }
        protected override void OnLostFocus(EventArgs e) { base.OnLostFocus(e); Invalidate(); }
        protected override void OnEnabledChanged(EventArgs e) { base.OnEnabledChanged(e); Invalidate(); }

        private IntPtr themedListHandle;

        protected override void WndProc(ref Message m)
        {
            if (m.Msg == WmCtlColorListBox && !Theme.HighContrast && m.LParam != IntPtr.Zero &&
                m.LParam != themedListHandle)
            {
                // The drop-down list is created lazily; apply the dark scrollbar
                // theme the first time the list asks for its colours.
                themedListHandle = m.LParam;
                SetWindowTheme(m.LParam, "DarkMode_Explorer", null);
            }
            if (m.Msg == WmEraseBkgnd)
            {
                m.Result = (IntPtr)1;
                return;
            }
            if (m.Msg == WmPaint)
            {
                var paint = new PaintStruct();
                IntPtr hdc = BeginPaint(Handle, out paint);
                using (var graphics = Graphics.FromHdc(hdc))
                    PaintCombo(graphics);
                EndPaint(Handle, ref paint);
                return;
            }
            base.WndProc(ref m);
        }

        private int ComboScale(Graphics graphics) => Math.Max(1, (int)Math.Round(graphics.DpiX / 96f));

        private void PaintCombo(Graphics graphics)
        {
            int scale = ComboScale(graphics);
            int width = Width, height = Height;
            using (var background = new SolidBrush(Enabled ? Theme.Panel : Theme.Hover))
                graphics.FillRectangle(background, 0, 0, width, height);
            var border = Focused && !Theme.HighContrast ? Theme.Accent : Theme.Line;
            using (var pen = new Pen(border))
                graphics.DrawRectangle(pen, 0, 0, width - 1, height - 1);

            // DropDownList combos paint their own selection; editable combos let
            // the native child edit control display any typed text instead.
            var text = DropDownStyle == ComboBoxStyle.DropDownList ? GetItemText(SelectedItem) : "";
            if (text.Length > 0)
            {
                int arrowZone = Math.Max(22 * scale, 24 * scale);
                var textBounds = new Rectangle(8 * scale, 0, Math.Max(1, width - arrowZone - 6 * scale), height);
                TextRenderer.DrawText(graphics, text, Font, textBounds,
                    Enabled ? Theme.Text : Theme.Disabled,
                    TextFormatFlags.Left | TextFormatFlags.VerticalCenter | TextFormatFlags.EndEllipsis | TextFormatFlags.NoPrefix);
            }

            // Chevron in the right-hand zone. Editable combos reserve a wider
            // native edit/button boundary, so keep the glyph inside that zone.
            using var arrowPen = new Pen(Enabled ? Theme.Muted : Theme.Disabled, 1.6f * scale)
            {
                StartCap = System.Drawing.Drawing2D.LineCap.Round,
                EndCap = System.Drawing.Drawing2D.LineCap.Round,
                LineJoin = System.Drawing.Drawing2D.LineJoin.Round
            };
            float cx = width - (DropDownStyle == ComboBoxStyle.DropDownList ? 15 : 11) * scale;
            float cy = height / 2f;
            float half = 4.5f * scale;
            float wing = 2.5f * scale;
            graphics.SmoothingMode = System.Drawing.Drawing2D.SmoothingMode.AntiAlias;
            graphics.DrawLines(arrowPen, new[]
            {
                new PointF(cx - half, cy - wing),
                new PointF(cx, cy + wing),
                new PointF(cx + half, cy - wing)
            });
        }
    }

    private static void ApplyExplorerTheme(Control control)
    {
        try
        {
            // Combo boxes need the common-file-dialog sub-app id for a dark
            // drop-down button; everything else uses the Explorer dark style.
            var subApp = control is ComboBox ? "DarkMode_CFD" : "DarkMode_Explorer";
            SetWindowTheme(control.Handle, subApp, null);
        }
        catch (Exception ex) when (ex is DllNotFoundException || ex is EntryPointNotFoundException || ex is ExternalException)
        {
        }
    }
}

internal static class DpiScale
{
    public static float Factor(int deviceDpi) => Math.Max(1f, deviceDpi / 96f);

    public static int Apply(int value, int deviceDpi) =>
        Math.Max(1, (int)Math.Round(value * Factor(deviceDpi)));
}

// Scales a freshly built logical (96 DPI) control tree to the current monitor
// DPI. Fonts are point-based and already scale with the device context, so
// only pixel geometry, spacing and absolute layout tracks are multiplied here.
internal static class DpiLayout
{
    // Current system DPI relative to 96 (1.5 at 150% scaling).
    public static float SystemScale()
    {
        try
        {
            using var graphics = Graphics.FromHwnd(IntPtr.Zero);
            return Math.Max(1f, graphics.DpiX / 96f);
        }
        catch (Exception ex) when (ex is ArgumentException || ex is ExternalException || ex is InvalidOperationException)
        {
            return 1f;
        }
    }

    public static void ScaleTree(Control root, float factor)
    {
        if (root is null || factor <= 0f || Math.Abs(factor - 1f) < 0.001f) return;
        ScaleControlAndChildren(root, factor);
    }

    private static void ScaleControlAndChildren(Control control, float factor)
    {
        control.Location = new Point(Scale(control.Left, factor), Scale(control.Top, factor));
        control.Size = new Size(Scale(control.Width, factor), Scale(control.Height, factor));
        control.Margin = ScalePadding(control.Margin, factor);
        control.Padding = ScalePadding(control.Padding, factor);
        if (control.MaximumSize.Width > 0 || control.MaximumSize.Height > 0)
            control.MaximumSize = new Size(
                control.MaximumSize.Width > 0 ? Scale(control.MaximumSize.Width, factor) : 0,
                control.MaximumSize.Height > 0 ? Scale(control.MaximumSize.Height, factor) : 0);
        if (control.MinimumSize.Width > 0 || control.MinimumSize.Height > 0)
            control.MinimumSize = new Size(
                control.MinimumSize.Width > 0 ? Scale(control.MinimumSize.Width, factor) : 0,
                control.MinimumSize.Height > 0 ? Scale(control.MinimumSize.Height, factor) : 0);
        if (control is TableLayoutPanel table)
        {
            foreach (ColumnStyle column in table.ColumnStyles)
                if (column.SizeType == SizeType.Absolute)
                    column.Width = ScaleF(column.Width, factor);
            foreach (RowStyle row in table.RowStyles)
                if (row.SizeType == SizeType.Absolute)
                    row.Height = ScaleF(row.Height, factor);
        }
        foreach (Control child in control.Controls)
            ScaleControlAndChildren(child, factor);
    }

    private static int Scale(int value, float factor) => Math.Max(0, (int)Math.Round(value * factor));
    private static float ScaleF(float value, float factor) => value * factor;
    private static Padding ScalePadding(Padding padding, float factor) => new(
        Scale(padding.Left, factor), Scale(padding.Top, factor),
        Scale(padding.Right, factor), Scale(padding.Bottom, factor));
}
