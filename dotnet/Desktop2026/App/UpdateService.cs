using System.ComponentModel;
using System.Diagnostics;
using System.IO.Compression;
using System.Net;
using System.Reflection;
using System.Runtime.InteropServices;
using System.Security.Cryptography;
using System.Text;
using System.Text.Json;
using System.Text.RegularExpressions;

namespace Khcm.Desktop;

// Finds, downloads and installs new versions published as GitHub releases of this (public)
// repository (docs/RELEASING.md). A release must carry the program as
// A Windows package (the publish folder at the root of the ZIP) and a
// "SHA256SUMS.txt" listing that ZIP. The checksum guards against a broken download; it does not
// prove who built the file, because both come from the same release.
internal static class UpdateService
{
    internal const string Owner = "OutsiderStudent", Repository = "khca-2026";
    internal const string ExecutableName = "KHCA-2026.exe";
    private const string ChecksumName = "SHA256SUMS.txt";

    private static readonly HttpClient Http = CreateClient();

    internal static ReleaseVersion Current { get; } = ReadCurrent();

    // Local builds carry the csproj version "x.y.z-dev"; only CI release builds get a real version.
    internal static bool IsDevelopmentBuild => Current.Pre == "dev" || Current.Pre.StartsWith("dev.", StringComparison.Ordinal);

    internal static string ReleasesPage => $"https://github.com/{Owner}/{Repository}/releases";

    private static string DataDirectory => Path.Combine(
        Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData), Program.ProductName);
    private static string UpdateDirectory => Path.Combine(DataDirectory, "update");
    internal static string LogPath => Path.Combine(DataDirectory, "update.log");

    private static HttpClient CreateClient()
    {
        // Company networks often sit behind an authenticating proxy; pass the Windows sign-in to it.
        var handler = new HttpClientHandler { DefaultProxyCredentials = CredentialCache.DefaultCredentials };
        var client = new HttpClient(handler) { Timeout = TimeSpan.FromSeconds(30) };
        client.DefaultRequestHeaders.UserAgent.ParseAdd($"KHCA-2026/{ReadCurrent()}");
        return client;
    }

    private static ReleaseVersion ReadCurrent()
    {
        var text = typeof(UpdateService).Assembly.GetCustomAttribute<AssemblyInformationalVersionAttribute>()?.InformationalVersion;
        return ReleaseVersion.TryParse(text, out var version) ? version : new ReleaseVersion(0, 0, 0, "dev");
    }

    // Returns the newest release that is newer than this program, or null when this is the newest.
    // A beta follows betas; a stable version only takes stable releases.
    internal static async Task<UpdateOffer?> CheckAsync(CancellationToken token)
    {
        try
        {
            using var request = new HttpRequestMessage(HttpMethod.Get,
                $"https://api.github.com/repos/{Owner}/{Repository}/releases?per_page=30");
            request.Headers.Accept.ParseAdd("application/vnd.github+json");
            using var response = await Http.SendAsync(request, HttpCompletionOption.ResponseHeadersRead, token);
            if (response.StatusCode == HttpStatusCode.NotFound)
                throw new UpdateException($"배포 저장소({Owner}/{Repository})를 찾을 수 없습니다.");
            if (response.StatusCode is HttpStatusCode.Forbidden or HttpStatusCode.TooManyRequests)
                throw new UpdateException("GitHub 요청 한도를 넘었습니다. 잠시 뒤 다시 확인하세요.");
            response.EnsureSuccessStatusCode();
            await using var stream = await response.Content.ReadAsStreamAsync(token);
            using var json = await JsonDocument.ParseAsync(stream, cancellationToken: token);

            UpdateOffer? best = null;
            foreach (var release in json.RootElement.EnumerateArray())
            {
                if (Flag(release, "draft") || Flag(release, "prerelease") && Current.Pre.Length == 0) continue;
                if (!ReleaseVersion.TryParse(Text(release, "tag_name"), out var version) || version.CompareTo(Current) <= 0) continue;
                if (best is not null && version.CompareTo(best.Version) <= 0) continue;
                string? package = null, packageName = null, checksum = null;
                var nativePackage = RuntimeInformation.OSArchitecture == Architecture.Arm64
                    ? $"KHCA-2026-{version}-win-arm64.zip"
                    : $"KHCA-2026-{version}-win-x64.zip";
                var fallbackPackage = $"KHCA-2026-{version}-win-x64.zip";
                if (release.TryGetProperty("assets", out var assets) && assets.ValueKind == JsonValueKind.Array)
                {
                    foreach (var asset in assets.EnumerateArray())
                    {
                        var name = Text(asset, "name");
                        var url = Text(asset, "browser_download_url");
                        if (name == ChecksumName) checksum = url;
                        else if (!string.IsNullOrEmpty(url) && (name == nativePackage || name == fallbackPackage && package is null))
                        {
                            package = url;
                            packageName = name;
                        }
                    }
                }
                // A release without both files cannot be checked, so it is never offered.
                if (package is null || packageName is null || checksum is null) continue;
                best = new UpdateOffer(version, Text(release, "body") ?? "", Text(release, "html_url") ?? ReleasesPage,
                    package, packageName, checksum);
            }
            return best;
        }
        catch (OperationCanceledException) when (token.IsCancellationRequested) { throw; }
        catch (Exception error) when (error is not UpdateException)
        {
            throw Translate(error);
        }
    }

    internal static async Task<PreparedUpdate> DownloadAsync(UpdateOffer offer, IProgress<double>? progress, CancellationToken token)
    {
        try
        {
            // Only one version is kept on disk; an older, unfinished download is thrown away.
            TryDeleteDirectory(UpdateDirectory);
            var folder = Path.Combine(UpdateDirectory, offer.Version.ToString());
            Directory.CreateDirectory(folder);
            var expected = await ReadChecksumAsync(offer, token);
            var package = Path.Combine(folder, "package.zip");

            using (var response = await Http.GetAsync(offer.PackageUrl, HttpCompletionOption.ResponseHeadersRead, token))
            {
                response.EnsureSuccessStatusCode();
                var total = response.Content.Headers.ContentLength ?? 0;
                await using var source = await response.Content.ReadAsStreamAsync(token);
                await using var target = new FileStream(package, FileMode.Create, FileAccess.Write, FileShare.None, 81920, useAsync: true);
                var buffer = new byte[81920];
                long done = 0;
                int read;
                while ((read = await source.ReadAsync(buffer, token)) > 0)
                {
                    await target.WriteAsync(buffer.AsMemory(0, read), token);
                    done += read;
                    if (total > 0) progress?.Report(Math.Min(1.0, (double)done / total));
                }
            }

            string actual;
            await using (var downloaded = File.OpenRead(package))
                actual = Convert.ToHexString(await SHA256.HashDataAsync(downloaded, token));
            if (!actual.Equals(expected, StringComparison.OrdinalIgnoreCase))
                throw new UpdateException("내려받은 파일의 SHA-256이 배포 정보와 달라 설치하지 않았습니다. 다시 시도하세요.");

            var files = Path.Combine(folder, "files");
            ZipFile.ExtractToDirectory(package, files, overwriteFiles: true);
            File.Delete(package);
            if (!File.Exists(Path.Combine(files, ExecutableName)))
                throw new UpdateException($"내려받은 파일에 {ExecutableName}이 없어 설치하지 않았습니다.");
            return new PreparedUpdate(offer.Version, files);
        }
        catch (OperationCanceledException) when (token.IsCancellationRequested) { throw; }
        catch (Exception error) when (error is not UpdateException)
        {
            throw Translate(error);
        }
    }

    private static async Task<string> ReadChecksumAsync(UpdateOffer offer, CancellationToken token)
    {
        var text = await Http.GetStringAsync(offer.ChecksumUrl, token);
        foreach (var line in text.Split('\n'))
        {
            var match = Regex.Match(line.Trim(), @"^([0-9A-Fa-f]{64})\s+\*?(.+)$");
            if (match.Success && match.Groups[2].Value.Trim() == offer.PackageName) return match.Groups[1].Value;
        }
        throw new UpdateException($"{ChecksumName}에 {offer.PackageName}의 SHA-256이 없어 설치하지 않았습니다.");
    }

    // Installing replaces the files beside KHCA-2026.exe, so that folder must be writable.
    internal static bool CanInstallHere(out string reason)
    {
        reason = "";
        var executable = Environment.ProcessPath;
        if (executable is null || !Path.GetFileName(executable).Equals(ExecutableName, StringComparison.OrdinalIgnoreCase))
        {
            reason = $"{ExecutableName}로 실행한 경우에만 자동으로 설치할 수 있습니다.";
            return false;
        }
        try
        {
            var probe = Path.Combine(AppContext.BaseDirectory, ".khca-update-test");
            File.WriteAllText(probe, "");
            File.Delete(probe);
            return true;
        }
        catch (Exception error) when (error is IOException or UnauthorizedAccessException)
        {
            reason = $"프로그램 폴더에 쓸 권한이 없습니다 ({AppContext.BaseDirectory}).";
            return false;
        }
    }

    // Starts a small batch script that waits for this process to exit, copies the new files over the
    // program folder and starts the program again. The script text is ASCII only: the folders, which
    // may contain Korean names, reach it through environment variables, so the code page of cmd.exe
    // does not matter.
    internal static void LaunchInstaller(PreparedUpdate update)
    {
        try
        {
            var target = AppContext.BaseDirectory.TrimEnd('\\', '/');
            var script = Path.Combine(UpdateDirectory, "apply-update.cmd");
            File.WriteAllText(script, InstallerScript.Replace("\r\n", "\n").Replace("\n", "\r\n"), Encoding.ASCII);
            var start = new ProcessStartInfo(script) { UseShellExecute = false, CreateNoWindow = true, WorkingDirectory = target };
            start.Environment["KHCA_PID"] = Environment.ProcessId.ToString(System.Globalization.CultureInfo.InvariantCulture);
            start.Environment["KHCA_SRC"] = update.SourceDirectory.TrimEnd('\\', '/');
            start.Environment["KHCA_DST"] = target;
            start.Environment["KHCA_LOG"] = LogPath;
            start.Environment["KHCA_VERSION"] = update.Version.ToString();
            using var process = Process.Start(start);
        }
        catch (Exception error) when (error is IOException or UnauthorizedAccessException or Win32Exception or InvalidOperationException)
        {
            throw new UpdateException($"업데이트 설치를 시작하지 못했습니다. 새 버전 파일은 {update.SourceDirectory}에 있습니다.", error);
        }
    }

    // robocopy retries locked files; exit codes of 8 and above mean some files were not copied.
    // When the old process does not exit within a minute nothing is copied.
    private const string InstallerScript = """"
        @echo off
        echo [%date% %time%] update to %KHCA_VERSION% >> "%KHCA_LOG%"
        set /a waited=0
        :wait
        tasklist /FI "PID eq %KHCA_PID%" /FO CSV /NH 2>nul | find """%KHCA_PID%""" >nul
        if errorlevel 1 goto copy
        set /a waited+=1
        if %waited% GEQ 60 goto giveup
        ping -n 2 127.0.0.1 >nul
        goto wait
        :copy
        robocopy "%KHCA_SRC%" "%KHCA_DST%" /E /R:30 /W:1 /NP /NJH /NJS >> "%KHCA_LOG%" 2>&1
        if errorlevel 8 goto failed
        echo [%date% %time%] done >> "%KHCA_LOG%"
        goto launch
        :failed
        echo [%date% %time%] some files were not copied >> "%KHCA_LOG%"
        :launch
        start "" "%KHCA_DST%\KHCA-2026.exe"
        exit /b 0
        :giveup
        echo [%date% %time%] the program did not exit; nothing was copied >> "%KHCA_LOG%"
        exit /b 1
        """";

    private static bool Flag(JsonElement element, string name) =>
        element.TryGetProperty(name, out var value) && value.ValueKind == JsonValueKind.True;

    private static string? Text(JsonElement element, string name) =>
        element.TryGetProperty(name, out var value) && value.ValueKind == JsonValueKind.String ? value.GetString() : null;

    private static void TryDeleteDirectory(string directory)
    {
        try
        {
            if (Directory.Exists(directory)) Directory.Delete(directory, recursive: true);
        }
        catch (Exception error) when (error is IOException or UnauthorizedAccessException)
        {
            // A leftover folder only costs disk space; extraction overwrites files anyway.
        }
    }

    private static UpdateException Translate(Exception error) => error switch
    {
        HttpRequestException => new UpdateException("업데이트 서버에 연결하지 못했습니다. 인터넷 연결이나 회사 방화벽을 확인하세요.", error),
        TaskCanceledException => new UpdateException("업데이트 서버의 응답이 없어 시간이 초과되었습니다.", error),
        JsonException => new UpdateException("업데이트 정보를 해석하지 못했습니다.", error),
        InvalidDataException => new UpdateException("내려받은 ZIP 파일이 손상되어 설치하지 않았습니다.", error),
        IOException or UnauthorizedAccessException => new UpdateException($"업데이트 파일을 저장하지 못했습니다 ({UpdateDirectory}).", error),
        _ => new UpdateException("업데이트 중 예상하지 못한 오류가 발생했습니다: " + error.Message, error),
    };
}

internal sealed class UpdateException(string message, Exception? inner = null) : Exception(message, inner);

internal sealed record UpdateOffer(ReleaseVersion Version, string Notes, string PageUrl,
    string PackageUrl, string PackageName, string ChecksumUrl);

internal sealed record PreparedUpdate(ReleaseVersion Version, string SourceDirectory);

// Semantic version (major.minor.patch[-prerelease][+build]); build metadata is ignored.
internal readonly record struct ReleaseVersion(int Major, int Minor, int Patch, string Pre) : IComparable<ReleaseVersion>
{
    private static readonly Regex Pattern = new(
        @"^v?(\d+)\.(\d+)\.(\d+)(?:-([0-9A-Za-z.-]+))?(?:\+[0-9A-Za-z.-]+)?$", RegexOptions.CultureInvariant);

    internal static bool TryParse(string? text, out ReleaseVersion version)
    {
        version = default;
        if (text is null) return false;
        var match = Pattern.Match(text.Trim());
        if (!match.Success ||
            !int.TryParse(match.Groups[1].Value, out var major) ||
            !int.TryParse(match.Groups[2].Value, out var minor) ||
            !int.TryParse(match.Groups[3].Value, out var patch)) return false;
        version = new ReleaseVersion(major, minor, patch, match.Groups[4].Success ? match.Groups[4].Value : "");
        return true;
    }

    // A prerelease sorts before its release; numeric identifiers compare as numbers and before words.
    public int CompareTo(ReleaseVersion other)
    {
        var core = (Major, Minor, Patch).CompareTo((other.Major, other.Minor, other.Patch));
        if (core != 0) return core;
        var pre = Pre ?? "";
        var otherPre = other.Pre ?? "";
        if (pre.Length == 0 || otherPre.Length == 0) return otherPre.Length.CompareTo(pre.Length);
        var left = pre.Split('.');
        var right = otherPre.Split('.');
        for (var i = 0; i < Math.Min(left.Length, right.Length); i++)
        {
            var leftNumber = int.TryParse(left[i], out var a);
            var rightNumber = int.TryParse(right[i], out var b);
            var compared = leftNumber && rightNumber ? a.CompareTo(b)
                : leftNumber ? -1 : rightNumber ? 1 : string.CompareOrdinal(left[i], right[i]);
            if (compared != 0) return compared;
        }
        return left.Length.CompareTo(right.Length);
    }

    public override string ToString() => $"{Major}.{Minor}.{Patch}" + (string.IsNullOrEmpty(Pre) ? "" : "-" + Pre);
}
