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
        BackColor = Color.FromArgb(12, 12, 13);
        ForeColor = Color.FromArgb(246, 246, 247);
        Font = new Font("Segoe UI", 9);

        var heading = new Label
        {
            Text = "Nias Workshop",
            Location = new Point(22, 18),
            Size = new Size(440, 32),
            Font = new Font("Segoe UI Semibold", 15, FontStyle.Bold),
            ForeColor = Color.FromArgb(246, 246, 247)
        };
        var subheading = new Label
        {
            Text = "3D PRINTING FILAMENT & SUPPLIES",
            Location = new Point(24, 50),
            Size = new Size(440, 20),
            Font = new Font("Segoe UI", 8, FontStyle.Bold),
            ForeColor = Color.FromArgb(157, 157, 163)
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
            ForeColor = Color.FromArgb(200, 200, 205),
            UseCompatibleTextRendering = true
        };
        var ok = new Button
        {
            Text = "OK",
            DialogResult = DialogResult.OK,
            Size = new Size(96, 34),
            Location = new Point(372, 308),
            BackColor = Color.FromArgb(247, 247, 248),
            ForeColor = Color.FromArgb(12, 12, 13),
            FlatStyle = FlatStyle.Flat,
            Font = new Font("Segoe UI", 9, FontStyle.Bold)
        };
        ok.FlatAppearance.BorderSize = 0;
        MainForm.MakeRounded(ok, 17);
        Controls.AddRange([heading, subheading, info, ok]);
        AcceptButton = ok;
        CancelButton = ok;
    }
}
