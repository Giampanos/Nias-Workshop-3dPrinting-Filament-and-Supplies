using System;
using System.Collections.Generic;
using System.Drawing;
using System.IO;
using System.Runtime.InteropServices;
using System.Security.Cryptography.X509Certificates;
using System.Threading.Tasks;
using System.Windows.Forms;

namespace NiasWorkshop;

public sealed partial class MainForm
{
    private bool checkForUpdates = SettingsStore.LoadCheckForUpdates();
    private Panel? aboutScroll;
    private Action? layoutAboutAction;
    private UpdateCheckResult? aboutLatestRelease;
    private bool aboutUpdateChecking;
    private bool aboutLayingOut;

    private Panel BuildAboutPage()
    {
        var page = new Panel
        {
            Dock = DockStyle.Fill,
            BackColor = ink,
            AutoScroll = true,
            Padding = new Padding(25, 10, 25, 56),
            Margin = Padding.Empty
        };
        Theme.EnableDarkTheme(page);
        aboutScroll = page;

        var assemblyVersion = typeof(MainForm).Assembly.GetName().Version ?? new Version(0, 0, 0, 0);
        var version = assemblyVersion.ToString(3);
        var fileVersion = assemblyVersion.ToString(4);
        var signing = AboutInfo.FormatSigning(AboutSigningSubject());

        // ── Identity card ────────────────────────────────────────────────
        var identity = new Panel { BackColor = panel };
        PaintAboutCard(identity);
        page.Controls.Add(identity);

        var logo = new PictureBox
        {
            BackColor = panel,
            SizeMode = PictureBoxSizeMode.Zoom,
            AccessibleName = "Nias Workshop logo",
            TabStop = false
        };
        try
        {
            using var stream = typeof(MainForm).Assembly.GetManifestResourceStream("NiasWorkshop.brand-mark.png");
            if (stream is not null)
                using (var image = Image.FromStream(stream))
                    logo.Image = new Bitmap(image);
        }
        catch (Exception ex) when (ex is ArgumentException || ex is IOException || ex is InvalidOperationException || ex is ExternalException)
        {
        }
        var brand = AboutLabel("NIAS WORKSHOP", Theme.Accent, Theme.SmallSemiboldFont);
        var appName = AboutLabel(AboutInfo.ProductName, Theme.Text, Theme.AboutTitleFont);
        var versionLabel = AboutLabel("Version " + version + "  \u2022  " + AboutInfo.LicenseName, Theme.Accent, Theme.SectionFont);
        var tagline = AboutLabel(AboutInfo.Tagline, Theme.Muted, Theme.BodyFont);
        identity.Controls.AddRange([logo, brand, appName, versionLabel, tagline]);

        // ── Application details ──────────────────────────────────────────
        var details = new Panel { BackColor = panel };
        PaintAboutCard(details);
        page.Controls.Add(details);
        var detailsTitle = AboutLabel("APPLICATION DETAILS", Theme.Accent, Theme.SectionFont);
        details.Controls.Add(detailsTitle);
        var detailKeys = new List<Label>();
        var detailValues = new List<Label>();
        void AddDetail(string key, string value)
        {
            var keyLabel = AboutLabel(key, Theme.Muted, Theme.SmallSemiboldFont, ContentAlignment.TopLeft);
            var valueLabel = AboutLabel(value, Theme.Text, Theme.BodyFont, ContentAlignment.TopLeft);
            details.Controls.Add(keyLabel);
            details.Controls.Add(valueLabel);
            detailKeys.Add(keyLabel);
            detailValues.Add(valueLabel);
        }
        AddDetail("Application", AboutInfo.ProductName);
        AddDetail("Version", AboutInfo.FormatVersion(version, fileVersion));
        AddDetail("Author", AboutInfo.Author);
        AddDetail("License", AboutInfo.LicenseName);
        AddDetail("Copyright", AboutInfo.Copyright);
        AddDetail("Platform", "Windows 10 or Windows 11  \u2022  " + AppInfo.TargetFramework);
        AddDetail("Code signing", signing);

        // ── Updates ──────────────────────────────────────────────────────
        var updates = new Panel { BackColor = panel };
        PaintAboutCard(updates);
        page.Controls.Add(updates);
        var updatesTitle = AboutLabel("UPDATES", Theme.Accent, Theme.SectionFont);
        updates.Controls.Add(updatesTitle);
        var updateStatus = AboutLabel(
            "Updates are checked when the app starts. You can also check now or update automatically.",
            Theme.Muted, Theme.BodyFont, ContentAlignment.TopLeft);
        updates.Controls.Add(updateStatus);
        var startupCheck = new CheckBox
        {
            Text = "Check for updates when the app starts",
            AutoSize = false,
            ForeColor = Theme.Text,
            BackColor = panel,
            Font = Theme.BodyFont,
            UseMnemonic = false,
            Checked = checkForUpdates,
            AccessibleName = "Check for updates when the app starts"
        };
        updates.Controls.Add(startupCheck);
        var checkUpdatesButton = Theme.MakeButton("Check for updates", Theme.Raised, Theme.Text);
        checkUpdatesButton.AutoSize = false;
        checkUpdatesButton.AccessibleName = "Check for updates";
        AddFocusCue(checkUpdatesButton);
        updates.Controls.Add(checkUpdatesButton);
        var downloadButton = Theme.MakePrimaryButton("Download latest version");
        downloadButton.AutoSize = false;
        downloadButton.Visible = false;
        downloadButton.AccessibleName = "Download latest version";
        AddFocusCue(downloadButton);
        updates.Controls.Add(downloadButton);

        // ── Privacy and safety ───────────────────────────────────────────
        var privacy = new Panel { BackColor = panel };
        PaintAboutCard(privacy);
        page.Controls.Add(privacy);
        var privacyTitle = AboutLabel("PRIVACY & SAFETY", Theme.Accent, Theme.SectionFont);
        var privacyText = AboutLabel(
            "\u2022  Everything runs locally: inventory, usage history, preferences and exported backups stay on this PC. " +
            "No installer, telemetry, accounts, analytics or background services.\r\n\r\n" +
            "\u2022  Inventory and history are stored inside this EXE in NTFS alternate data streams. " +
            @"HKCU\Software\NiasWorkshop keeps low-stock thresholds, the update preference, window placement, " +
            "per-tab view state, and the last-seen EXE path and item counts used for the missing-inventory warning.\r\n\r\n" +
            "\u2022  When updates are enabled, the app asks GitHub for the latest release number at startup. " +
            "No inventory or usage data is sent (the request includes the app version and your IP address, " +
            "like any web request). Checking on this page contacts GitHub only when clicked; links open in " +
            "your default browser.\r\n\r\n" +
            "\u2022  Low-stock alerts and run-out forecasts are estimates based on recorded usage and your " +
            "thresholds, not a guarantee.",
            Theme.Muted, Theme.BodyFont, ContentAlignment.TopLeft);
        privacy.Controls.AddRange([privacyTitle, privacyText]);

        // ── Links and utilities ──────────────────────────────────────────
        var links = new Panel { BackColor = panel };
        PaintAboutCard(links);
        page.Controls.Add(links);
        var linksTitle = AboutLabel("LINKS & UTILITIES", Theme.Accent, Theme.SectionFont);
        links.Controls.Add(linksTitle);
        var repositoryButton = AboutButton("Open GitHub repository");
        var releasesButton = AboutButton("Latest release");
        var signingButton = AboutButton("Code signing policy");
        var licenseButton = AboutButton("MIT license");
        var copyButton = AboutButton("Copy version info");
        Button[] linkButtons = [repositoryButton, releasesButton, signingButton, licenseButton, copyButton];
        foreach (var button in linkButtons)
        {
            AddFocusCue(button);
            links.Controls.Add(button);
        }
        var linksStatus = AboutLabel("Links open in your default browser.", Theme.Muted, Theme.BodyFont, ContentAlignment.TopLeft);
        links.Controls.Add(linksStatus);

        startupCheck.CheckedChanged += (_, _) =>
        {
            checkForUpdates = startupCheck.Checked;
            SettingsStore.SaveCheckForUpdates(checkForUpdates);
            LayoutAboutPage();
        };
        repositoryButton.Click += (_, _) => OpenAboutUrl(AboutInfo.RepositoryUrl, "the GitHub repository", linksStatus);
        releasesButton.Click += (_, _) => OpenAboutUrl(AboutInfo.ReleasesUrl, "the latest release page", linksStatus);
        signingButton.Click += (_, _) => OpenAboutUrl(AboutInfo.SigningPolicyUrl, "the code signing policy", linksStatus);
        licenseButton.Click += (_, _) => OpenAboutUrl(AboutInfo.LicenseUrl, "the MIT license", linksStatus);
        copyButton.Click += (_, _) =>
        {
            var clipboard = AboutInfo.BuildClipboardText(version, fileVersion, signing);
            try
            {
                Clipboard.SetText(clipboard);
                linksStatus.ForeColor = Theme.Muted;
                linksStatus.Text = "Version information copied to the clipboard.";
            }
            catch (Exception ex) when (ex is ExternalException || ex is System.Threading.ThreadStateException)
            {
                linksStatus.ForeColor = Theme.Danger;
                linksStatus.Text = "The clipboard is busy. Try copying again.";
            }
            LayoutAboutPage();
        };
        checkUpdatesButton.Click += (_, _) =>
        {
            if (aboutUpdateChecking) return;
            aboutUpdateChecking = true;
            aboutLatestRelease = null;
            checkUpdatesButton.Enabled = false;
            checkUpdatesButton.Text = "Checking...";
            updateStatus.ForeColor = Theme.Muted;
            updateStatus.Text = "Checking GitHub for the latest release...";
            downloadButton.Visible = false;
            LayoutAboutPage();
            var currentVersion = AppInfo.ReleaseVersion();
            Task.Run(() =>
            {
                UpdateCheckResult result;
                try
                {
                    result = UpdateChecker.Check(currentVersion);
                }
                catch
                {
                    result = new UpdateCheckResult
                    {
                        CurrentVersion = currentVersion,
                        Error = "Could not check for updates. Try again later."
                    };
                }
                if (IsDisposed || Disposing || !IsHandleCreated) return;
                try
                {
                    BeginInvoke((Action)(() =>
                    {
                        if (IsDisposed || Disposing) return;
                        aboutUpdateChecking = false;
                        checkUpdatesButton.Enabled = true;
                        checkUpdatesButton.Text = "Check for updates";
                        if (!string.IsNullOrEmpty(result.Error))
                        {
                            updateStatus.ForeColor = Theme.Amber;
                            updateStatus.Text = result.Error;
                            downloadButton.Visible = false;
                            aboutLatestRelease = null;
                        }
                        else if (result.UpdateAvailable)
                        {
                            updateStatus.ForeColor = Theme.Text;
                            updateStatus.Text = "Version " + result.LatestVersion +
                                " is available. You have " + currentVersion +
                                ". Click Download latest version to update automatically.";
                            downloadButton.Visible = true;
                            aboutLatestRelease = result;
                        }
                        else
                        {
                            updateStatus.ForeColor = Theme.Accent;
                            updateStatus.Text = "You have the latest version (" + result.LatestVersion + ").";
                            downloadButton.Visible = false;
                            aboutLatestRelease = null;
                        }
                        LayoutAboutPage();
                    }));
                }
                catch (ObjectDisposedException)
                {
                }
                catch (InvalidOperationException)
                {
                }
            });
        };
        downloadButton.Click += (_, _) =>
        {
            var release = aboutLatestRelease;
            if (release is null) return;
            if (DownloadAndApplyUpdate(release)) Close();
        };

        Action layout = () =>
        {
            if (page.IsDisposed || page.ClientSize.Width <= 1) return;
            var scrollY = Math.Max(0, -page.AutoScrollPosition.Y);
            // Child bounds are in content coordinates, so drop the scroll offset
            // while positioning and put it back once the cards are measured.
            if (scrollY > 0) page.AutoScrollPosition = new Point(0, 0);
            var reserve = page.VerticalScroll.Visible ? 0 : SystemInformation.VerticalScrollBarWidth;
            var side = S(25);
            var top = S(10);
            var bottom = S(56);
            var cardWidth = Math.Max(S(420), page.ClientSize.Width - reserve - side * 2);
            var pad = S(17);
            var inner = Math.Max(S(240), cardWidth - pad * 2 - 2);
            var gap = S(12);
            var y = top;

            // Identity card.
            var logoSize = S(96);
            logo.SetBounds(pad, pad, logoSize, logoSize);
            var textX = pad + logoSize + S(18);
            var textWidth = Math.Max(S(200), inner - logoSize - S(18));
            brand.Location = new Point(textX, pad - S(1));
            brand.Width = textWidth;
            brand.Height = MeasureAboutText(brand, textWidth);
            appName.Location = new Point(textX, brand.Bottom + S(2));
            appName.Width = textWidth;
            appName.Height = MeasureAboutText(appName, textWidth);
            versionLabel.Location = new Point(textX, appName.Bottom + S(3));
            versionLabel.Width = textWidth;
            versionLabel.Height = MeasureAboutText(versionLabel, textWidth);
            tagline.Location = new Point(textX, versionLabel.Bottom + S(6));
            tagline.Width = textWidth;
            tagline.Height = MeasureAboutText(tagline, textWidth);
            var identityHeight = Math.Max(pad + logoSize + pad, tagline.Bottom + pad);
            identity.SetBounds(side, y, cardWidth, identityHeight);
            y += identityHeight + gap;

            // Application details card.
            detailsTitle.SetBounds(pad, pad - S(2), inner, MeasureAboutText(detailsTitle, inner));
            var rowY = detailsTitle.Bottom + S(10);
            var keyWidth = S(124);
            var valueX = pad + keyWidth + S(10);
            var valueWidth = Math.Max(S(160), inner - keyWidth - S(10));
            for (var i = 0; i < detailKeys.Count; i++)
            {
                var keyLabel = detailKeys[i];
                var valueLabel = detailValues[i];
                keyLabel.Location = new Point(pad, rowY + S(1));
                keyLabel.Width = keyWidth;
                keyLabel.Height = MeasureAboutText(keyLabel, keyWidth);
                valueLabel.Location = new Point(valueX, rowY);
                valueLabel.Width = valueWidth;
                valueLabel.Height = MeasureAboutText(valueLabel, valueWidth);
                rowY += Math.Max(keyLabel.Height, valueLabel.Height) + S(8);
            }
            var detailsHeight = rowY - S(8) + pad;
            details.SetBounds(side, y, cardWidth, detailsHeight);
            y += detailsHeight + gap;

            // Updates card.
            updatesTitle.SetBounds(pad, pad - S(2), inner, MeasureAboutText(updatesTitle, inner));
            updateStatus.Location = new Point(pad, updatesTitle.Bottom + S(10));
            updateStatus.Width = inner;
            updateStatus.Height = MeasureAboutText(updateStatus, inner);
            startupCheck.SetBounds(pad, updateStatus.Bottom + S(8), Math.Max(S(200), inner), S(22));
            var updateButtonY = startupCheck.Bottom + S(10);
            var checkWidth = Math.Max(S(140), TextRenderer.MeasureText(checkUpdatesButton.Text, checkUpdatesButton.Font).Width + S(26));
            checkUpdatesButton.SetBounds(pad, updateButtonY, checkWidth, S(34));
            var updateRowBottom = updateButtonY + S(34);
            if (downloadButton.Visible)
            {
                var downloadWidth = Math.Max(S(170), TextRenderer.MeasureText(downloadButton.Text, downloadButton.Font).Width + S(26));
                var downloadX = pad + checkWidth + S(8);
                if (downloadX + downloadWidth > pad + inner)
                {
                    downloadX = pad;
                    updateButtonY += S(34) + S(8);
                    updateRowBottom = updateButtonY + S(34);
                }
                downloadButton.SetBounds(downloadX, updateButtonY, downloadWidth, S(34));
            }
            var updatesHeight = updateRowBottom + pad;
            updates.SetBounds(side, y, cardWidth, updatesHeight);
            y += updatesHeight + gap;

            // Privacy and safety card.
            privacyTitle.SetBounds(pad, pad - S(2), inner, MeasureAboutText(privacyTitle, inner));
            privacyText.Location = new Point(pad, privacyTitle.Bottom + S(10));
            privacyText.Width = inner;
            privacyText.Height = MeasureAboutText(privacyText, inner);
            var privacyHeight = privacyText.Bottom + pad;
            privacy.SetBounds(side, y, cardWidth, privacyHeight);
            y += privacyHeight + gap;

            // Links and utilities card.
            linksTitle.SetBounds(pad, pad - S(2), inner, MeasureAboutText(linksTitle, inner));
            var buttonX = pad;
            var buttonY = linksTitle.Bottom + S(10);
            var buttonHeight = S(34);
            var buttonGap = S(8);
            foreach (var button in linkButtons)
            {
                var buttonWidth = Math.Max(S(112), TextRenderer.MeasureText(button.Text, button.Font).Width + S(26));
                if (buttonX > pad && buttonX + buttonWidth > pad + inner)
                {
                    buttonX = pad;
                    buttonY += buttonHeight + buttonGap;
                }
                button.SetBounds(buttonX, buttonY, buttonWidth, buttonHeight);
                buttonX += buttonWidth + buttonGap;
            }
            linksStatus.Location = new Point(pad, buttonY + buttonHeight + S(10));
            linksStatus.Width = inner;
            linksStatus.Height = MeasureAboutText(linksStatus, inner);
            var linksHeight = linksStatus.Bottom + pad;
            links.SetBounds(side, y, cardWidth, linksHeight);
            y += linksHeight + S(4);

            page.AutoScrollMinSize = new Size(0, y + bottom);
            page.PerformLayout();
            if (scrollY > 0 && page.VerticalScroll.Visible)
                page.AutoScrollPosition = new Point(0, scrollY);
        };
        layoutAboutAction = layout;
        page.ClientSizeChanged += (_, _) => LayoutAboutPage();
        page.HandleCreated += (_, _) => LayoutAboutPage();
        return page;
    }

    private void LayoutAboutPage()
    {
        if (aboutLayingOut) return;
        if (IsDisposed || Disposing) return;
        if (aboutScroll is null || aboutScroll.IsDisposed) return;
        if (aboutScroll.ClientSize.Width <= 1) return;
        aboutLayingOut = true;
        try { layoutAboutAction?.Invoke(); }
        finally { aboutLayingOut = false; }
    }

    private static Label AboutLabel(string text, Color foreground, Font font,
        ContentAlignment align = ContentAlignment.MiddleLeft) =>
        new()
        {
            Text = text,
            AutoSize = false,
            ForeColor = foreground,
            BackColor = Theme.Panel,
            Font = font,
            TextAlign = align,
            UseMnemonic = false
        };

    private static Button AboutButton(string text)
    {
        var button = Theme.MakeButton(text, Theme.Raised, Theme.Text);
        button.AutoSize = false;
        button.AccessibleName = text;
        return button;
    }

    private static void PaintAboutCard(Panel card)
    {
        card.Paint += (_, e) =>
        {
            using var pen = new Pen(Theme.Line);
            e.Graphics.DrawRectangle(pen, 0, 0, card.Width - 1, card.Height - 1);
        };
    }

    private static int MeasureAboutText(Label label, int width)
    {
        var safeWidth = Math.Max(40, width);
        var flags = TextFormatFlags.WordBreak | TextFormatFlags.TextBoxControl | TextFormatFlags.NoPrefix;
        var measured = TextRenderer.MeasureText(label.Text ?? "", label.Font,
            new Size(safeWidth, int.MaxValue), flags);
        var preferred = label.GetPreferredSize(new Size(safeWidth, 0)).Height;
        return Math.Max(label.Font.Height + 2, Math.Max(measured.Height, preferred) + 2);
    }

    private static string? AboutSigningSubject()
    {
        try
        {
            var path = typeof(MainForm).Assembly.Location;
            if (string.IsNullOrEmpty(path)) path = Application.ExecutablePath;
            var certificate = X509Certificate.CreateFromSignedFile(path);
            return certificate?.Subject;
        }
        catch
        {
            return null;
        }
    }

    private void OpenAboutUrl(string url, string label, Label statusLabel)
    {
        try
        {
            System.Diagnostics.Process.Start(new System.Diagnostics.ProcessStartInfo
            {
                FileName = url,
                UseShellExecute = true
            });
            statusLabel.ForeColor = Theme.Muted;
            statusLabel.Text = "Opened " + label + " in your default browser.";
        }
        catch (Exception ex) when (ex is System.ComponentModel.Win32Exception || ex is InvalidOperationException ||
                                   ex is ObjectDisposedException || ex is FileNotFoundException)
        {
            statusLabel.ForeColor = Theme.Danger;
            statusLabel.Text = "Could not open " + label + ". Visit " + url;
        }
        LayoutAboutPage();
    }
}
