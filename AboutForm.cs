using System;
using System.Drawing;
using System.Runtime.InteropServices;
using System.Windows.Forms;

namespace NiasWorkshop;

internal sealed class AboutForm : Form
{
    public AboutForm()
    {
        Text = "About Nias Workshop";
        ClientSize = new Size(560, 420);
        StartPosition = FormStartPosition.CenterParent;
        FormBorderStyle = FormBorderStyle.FixedDialog;
        MinimizeBox = false;
        MaximizeBox = false;
        AutoScaleMode = AutoScaleMode.Dpi;
        BackColor = Theme.Ink;
        ForeColor = Theme.Text;
        Font = Theme.BodyFont;
        WindowAppearance.Attach(this);

        var brandMark = new PictureBox
        {
            Location = new Point(24, 22),
            Size = new Size(72, 72),
            BackColor = Theme.Ink,
            SizeMode = PictureBoxSizeMode.Zoom,
            AccessibleName = "Nias Workshop logo",
            TabStop = false
        };
        try
        {
            using var stream = typeof(AboutForm).Assembly.GetManifestResourceStream("NiasWorkshop.brand-mark.png");
            if (stream is not null)
                using (var image = Image.FromStream(stream))
                    brandMark.Image = new Bitmap(image);
        }
        catch (Exception ex) when (ex is ArgumentException || ex is System.IO.IOException || ex is InvalidOperationException || ex is ExternalException)
        {
        }

        var heading = new Label
        {
            Text = "Nias Workshop",
            Location = new Point(112, 20),
            Size = new Size(424, 34),
            Font = Theme.DialogTitleFont,
            ForeColor = Theme.Text,
            BackColor = Theme.Ink,
            TextAlign = ContentAlignment.MiddleLeft,
            UseMnemonic = false
        };
        var subheading = new Label
        {
            Text = "3D PRINTING FILAMENT & SUPPLIES",
            Location = new Point(114, 56),
            Size = new Size(424, 16),
            Font = Theme.SmallSemiboldFont,
            ForeColor = Theme.Accent,
            BackColor = Theme.Ink,
            TextAlign = ContentAlignment.MiddleLeft,
            UseMnemonic = false
        };
        var tagline = new Label
        {
            Text = "Local inventory. Stored inside this EXE.",
            Location = new Point(114, 76),
            Size = new Size(424, 16),
            Font = Theme.RowDetailFont,
            ForeColor = Theme.Muted,
            BackColor = Theme.Ink,
            TextAlign = ContentAlignment.MiddleLeft,
            UseMnemonic = false
        };
        var divider = new Panel
        {
            Location = new Point(24, 108),
            Size = new Size(512, 1),
            BackColor = Theme.Line
        };
        var info = new Label
        {
            Text =
                "Version: " + AppInfo.VersionText() + Environment.NewLine +
                "Build: " + AppInfo.BuildDateText() + Environment.NewLine +
                "Runtime: " + AppInfo.RuntimeText() + Environment.NewLine + Environment.NewLine +
                "Inventory and the bounded usage history (latest 500 events) are stored inside this EXE in NTFS " +
                "alternate data streams, with 10 rotating backup streams. No automatic sidecar files are created." + Environment.NewLine + Environment.NewLine +
                "A small last-known summary (EXE path and item counts, no inventory contents) is remembered in " +
                @"HKCU\Software\NiasWorkshop for missing-stream warnings. Low-stock thresholds are also stored there.",
            Location = new Point(24, 124),
            Size = new Size(512, 224),
            Font = Theme.RowDetailFont,
            ForeColor = Theme.SoftText,
            BackColor = Theme.Ink,
            UseMnemonic = false
        };
        var ok = Theme.MakePrimaryButton("OK");
        ok.AutoSize = false;
        ok.DialogResult = DialogResult.OK;
        ok.Size = new Size(92, 34);
        ok.Location = new Point(444, 364);
        ok.AccessibleName = "OK";
        MainForm.AddFocusCue(ok);

        Controls.AddRange([brandMark, heading, subheading, tagline, divider, info, ok]);
        AcceptButton = ok;
        CancelButton = ok;
        DpiLayout.ScaleTree(this, DpiLayout.SystemScale());
    }
}
