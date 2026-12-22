using System;
using System.Text;

namespace NiasWorkshop;

// Product metadata shown on the About tab and copied to the clipboard.
internal static class AboutInfo
{
    public const string ProductName = AppInfo.ProductName;
    public const string Author = "Nias Workshop (GitHub @Giampanos)";
    public const string LicenseName = "MIT License";
    public const string Copyright = "Copyright (c) 2026 Nias Workshop";
    public const string RepositoryUrl = AppInfo.RepositoryUrl;
    public const string ReleasesUrl = AppInfo.RepositoryUrl + "/releases/latest";
    public const string SigningPolicyUrl = AppInfo.RepositoryUrl + "/blob/main/CODE_SIGNING_POLICY.md";
    public const string LicenseUrl = AppInfo.RepositoryUrl + "/blob/main/LICENSE";
    public const string Tagline = "Portable filament, SLA resin, nozzle and shopping inventory stored inside one EXE.";

    public static string FormatVersion(string version, string fileVersion)
    {
        var text = "Version " + (string.IsNullOrEmpty(version) ? "unknown" : version);
        if (!string.IsNullOrEmpty(fileVersion)) text += " (build " + fileVersion + ")";
        return text;
    }

    public static string FormatSigning(string? subject)
    {
        if (string.IsNullOrEmpty(subject))
            return "Unsigned build. Release EXEs are published with a SHA-256 checksum to verify downloads.";
        return "Signed with " + subject + ". Verify downloads with the published SHA-256 checksum.";
    }

    public static string BuildClipboardText(string version, string fileVersion, string signing)
    {
        var text = new StringBuilder();
        text.AppendLine(ProductName);
        text.AppendLine("Version: " + (string.IsNullOrEmpty(version) ? "unknown" : version) +
            (string.IsNullOrEmpty(fileVersion) ? "" : " (build " + fileVersion + ")"));
        text.AppendLine("Author: " + Author);
        text.AppendLine("License: " + LicenseName);
        text.AppendLine(Copyright);
        text.AppendLine("Repository: " + RepositoryUrl);
        if (!string.IsNullOrEmpty(signing))
            text.AppendLine("Code signing: " + signing);
        return text.ToString();
    }
}
