using System;
using System.Collections.Generic;
using System.Globalization;
using System.IO;
using System.Linq;
using System.Net;
using System.Text;
using System.Text.RegularExpressions;
using System.Web.Script.Serialization;

namespace NiasWorkshop;

internal sealed class UpdateReleaseInfo
{
    public string TagVersion { get; set; } = "";
    public string DownloadUrl { get; set; } = "";
    public string Sha256 { get; set; } = "";
}

internal sealed class UpdateCheckResult
{
    public string CurrentVersion { get; set; } = "";
    public string LatestVersion { get; set; } = "";
    public bool UpdateAvailable { get; set; }
    public string DownloadUrl { get; set; } = "";
    public string ExpectedSha256 { get; set; } = "";
    public string Error { get; set; } = "";
}

internal sealed class GitHubReleasePayload
{
    public string? tag_name { get; set; }
    public List<GitHubReleaseAsset>? assets { get; set; }
}

internal sealed class GitHubReleaseAsset
{
    public string? name { get; set; }
    public string? browser_download_url { get; set; }
    public string? digest { get; set; }
    public long size { get; set; }
}

// GitHub release check used at startup. Network access happens only when Check is called.
internal static class UpdateChecker
{
    private static readonly JavaScriptSerializer Serializer = new()
    {
        MaxJsonLength = 2_000_000,
        RecursionLimit = 64
    };

    public static UpdateCheckResult Check(string currentVersion)
    {
        var result = new UpdateCheckResult
        {
            CurrentVersion = NormalizeVersion(currentVersion),
            DownloadUrl = AppInfo.LatestDownloadUrl
        };
        try
        {
            // GitHub requires TLS 1.2. OR-ing keeps this compatible across .NET Framework builds.
            try { ServicePointManager.SecurityProtocol |= SecurityProtocolType.Tls12; }
            catch { }

            var request = (HttpWebRequest)WebRequest.Create(AppInfo.LatestReleaseApiUrl);
            request.Method = "GET";
            request.UserAgent = "NiasWorkshop/" + result.CurrentVersion;
            request.Accept = "application/vnd.github+json";
            request.Timeout = 10000;
            request.ReadWriteTimeout = 10000;
            request.AutomaticDecompression = DecompressionMethods.GZip | DecompressionMethods.Deflate;
            string json;
            using (var response = (HttpWebResponse)request.GetResponse())
            using (var reader = new StreamReader(response.GetResponseStream(), Encoding.UTF8))
                json = reader.ReadToEnd();

            var release = ParseRelease(json);
            result.LatestVersion = release.TagVersion;
            result.DownloadUrl = release.DownloadUrl;
            result.ExpectedSha256 = release.Sha256;
            result.UpdateAvailable = CompareVersions(result.LatestVersion, result.CurrentVersion) > 0;
            return result;
        }
        catch (WebException ex)
        {
            if (ex.Response is HttpWebResponse response && response.StatusCode == HttpStatusCode.NotFound)
                result.Error = "No published release was found. Try again later.";
            else
                result.Error = "Could not check for updates. Check your internet connection and try again.";
            return result;
        }
        catch (Exception)
        {
            result.Error = "Could not check for updates. Try again later.";
            return result;
        }
    }

    public static UpdateReleaseInfo ParseRelease(string json)
    {
        GitHubReleasePayload? payload;
        try
        {
            payload = Serializer.Deserialize<GitHubReleasePayload>(json ?? "");
        }
        catch (Exception ex) when (ex is ArgumentException || ex is InvalidOperationException)
        {
            throw new FormatException("The GitHub release response could not be read.", ex);
        }
        if (payload is null || string.IsNullOrWhiteSpace(payload.tag_name))
            throw new FormatException("The GitHub response did not include a release tag.");

        var assets = payload.assets ?? new List<GitHubReleaseAsset>();
        var exeAsset = assets.FirstOrDefault(asset =>
            asset is not null && IsExecutableAssetName(asset.name));
        if (exeAsset is null)
            throw new FormatException("The latest GitHub release does not include the application executable.");

        var downloadUrl = (exeAsset.browser_download_url ?? "").Trim();
        if (!IsAllowedDownloadUrl(downloadUrl))
            throw new FormatException("The release download URL is not a GitHub HTTPS URL.");

        var sha256 = NormalizeSha256(exeAsset.digest);
        if (sha256.Length != 64)
            throw new FormatException("The latest GitHub release executable is missing its SHA-256 digest.");

        return new UpdateReleaseInfo
        {
            TagVersion = NormalizeVersion(payload.tag_name),
            DownloadUrl = downloadUrl,
            Sha256 = sha256
        };
    }

    public static bool IsAllowedDownloadUrl(string? url)
    {
        if (!Uri.TryCreate(url, UriKind.Absolute, out var uri)) return false;
        if (!string.Equals(uri.Scheme, Uri.UriSchemeHttps, StringComparison.OrdinalIgnoreCase)) return false;
        if (!string.IsNullOrEmpty(uri.UserInfo)) return false;
        return string.Equals(uri.Host, "github.com", StringComparison.OrdinalIgnoreCase);
    }

    private static bool IsExecutableAssetName(string? name)
    {
        if (string.IsNullOrWhiteSpace(name)) return false;
        return name!.EndsWith(".exe", StringComparison.OrdinalIgnoreCase);
    }

    public static string NormalizeSha256(string? digest)
    {
        var value = (digest ?? "").Trim();
        if (value.StartsWith("sha256:", StringComparison.OrdinalIgnoreCase))
            value = value.Substring(7).Trim();
        value = value.ToLowerInvariant();
        if (value.Length != 64) return "";
        foreach (var character in value)
        {
            var isHex = (character >= '0' && character <= '9') ||
                        (character >= 'a' && character <= 'f');
            if (!isHex) return "";
        }
        return value;
    }

    public static bool IsNewer(string? latestVersion, string? currentVersion) =>
        CompareVersions(latestVersion, currentVersion) > 0;

    public static int CompareVersions(string? left, string? right)
    {
        var leftParts = ParseVersionParts(left);
        var rightParts = ParseVersionParts(right);
        var count = Math.Max(leftParts.Length, rightParts.Length);
        for (var i = 0; i < count; i++)
        {
            var leftPart = i < leftParts.Length ? leftParts[i] : 0;
            var rightPart = i < rightParts.Length ? rightParts[i] : 0;
            if (leftPart != rightPart) return leftPart.CompareTo(rightPart);
        }
        return 0;
    }

    public static string NormalizeVersion(string? version)
    {
        var value = (version ?? "").Trim();
        if (value.Length > 0 && (value[0] == 'v' || value[0] == 'V'))
            value = value.Substring(1);
        return value;
    }

    private static int[] ParseVersionParts(string? version)
    {
        var value = NormalizeVersion(version);
        var parts = value.Split('.');
        var numbers = new List<int>();
        foreach (var part in parts)
        {
            var match = Regex.Match(part, "^\\d+");
            var parsed = 0;
            if (match.Success)
                int.TryParse(match.Value, NumberStyles.Integer, CultureInfo.InvariantCulture, out parsed);
            numbers.Add(parsed);
        }
        if (numbers.Count == 0) numbers.Add(0);
        return numbers.ToArray();
    }
}
