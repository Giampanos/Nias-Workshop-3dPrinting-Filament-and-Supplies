using System;
using System.Drawing;
using System.Windows.Forms;

namespace NiasWorkshop;

internal sealed class AboutForm : Form
{
    public AboutForm()
    {
        Text = "About Nias Workshop";
        Width = 500;
        Height = 390;
        StartPosition = FormStartPosition.CenterParent;
        FormBorderStyle = FormBorderStyle.FixedDialog;
        MinimizeBox = false;
        MaximizeBox = false;
        BackColor = Theme.Ink;
        ForeColor = Theme.Text;
        Font = new Font("Segoe UI", 9);
        WindowAppearance.Attach(this);

        var heading = new Label
        {
            Text = "Nias Workshop",
            Location = new Point(22, 18),
            Size = new Size(440, 32),
            Font = new Font("Segoe UI Semibold", 15, FontStyle.Bold),
            ForeColor = Theme.Text
        };
        var subheading = new Label
        {
            Text = "3D PRINTING FILAMENT & SUPPLIES",
            Location = new Point(24, 50),
            Size = new Size(440, 20),
            Font = new Font("Segoe UI", 8, FontStyle.Bold),
            ForeColor = Theme.Muted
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
            Location = new Point(24, 84),
            Size = new Size(440, 220),
            ForeColor = Theme.SoftText,
            UseCompatibleTextRendering = true
        };
        var ok = new Button
        {
            Text = "OK",
            DialogResult = DialogResult.OK,
            Size = new Size(96, 34),
            Location = new Point(372, 308),
            BackColor = Theme.Accent,
            ForeColor = Theme.Ink,
            FlatStyle = FlatStyle.Flat,
            Font = new Font("Segoe UI", 9, FontStyle.Bold),
            AccessibleName = "OK"
        };
        ok.FlatAppearance.BorderSize = 0;
        MainForm.AddFocusCue(ok);
        MainForm.MakeRounded(ok, 17);
        Controls.AddRange([heading, subheading, info, ok]);
        AcceptButton = ok;
        CancelButton = ok;
    }
}
