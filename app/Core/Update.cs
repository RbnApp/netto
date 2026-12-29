using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Net;
using System.Net.Http;
using System.Runtime.Serialization;
using System.Runtime.Serialization.Json;
using System.Security.Cryptography;
using System.Text.RegularExpressions;
using System.Threading;
using System.Threading.Tasks;

namespace Netto.Core
{
    /// <summary>Where releases are looked up and where setup files may come from.</summary>
    public sealed class UpdateSource
    {
        public string LatestUrl { get; }
        public string DownloadPrefix { get; }

        internal UpdateSource(string latestUrl, string downloadPrefix)
        {
            LatestUrl = latestUrl;
            DownloadPrefix = downloadPrefix;
        }

        private static readonly UpdateSource GitHub = new UpdateSource(
            "https://api.github.com/repos/RbnApp/netto/releases/latest",
            "https://github.com/RbnApp/netto/releases/download/");

        public static UpdateSource Default
        {
            get
            {
#if NETTO_UPDATE_TEST
                // Trial builds only (-p:UpdateTest=true): a local stand-in for GitHub. Release builds have no such switch.
                var test = Environment.GetEnvironmentVariable("NETTO_UPDATE_SOURCE");
                if (!string.IsNullOrEmpty(test)) return new UpdateSource(test + "latest", test);
#endif
                return GitHub;
            }
        }

        /// <summary>Only files of this source: the address must stay under the prefix after "." and ".." are resolved.</summary>
        public bool Allows(string url) =>
            Uri.TryCreate(url, UriKind.Absolute, out var u) &&
            u.AbsoluteUri.StartsWith(DownloadPrefix, StringComparison.OrdinalIgnoreCase);
    }

    public sealed class Release
    {
        public Version Version;
        public string Notes = "";
        public string FileName;
        public string Url;
        public long Size;
        /// <summary>Lower-case hex; null when the release does not tell it, and then nothing is installed.</summary>
        public string Sha256;
    }

    /// <summary>Looks up the latest release, downloads its setup file and checks it. No WPF here.</summary>
    public static class Update
    {
        /// <summary>No real setup is near this; a larger answer is not downloaded.</summary>
        private const long MaxSize = 200L * 1024 * 1024;

        private static readonly TimeSpan CheckTimeout = TimeSpan.FromSeconds(15);
        private static readonly TimeSpan StallTimeout = TimeSpan.FromSeconds(30);

        public static string SetupName(Version version) => Product.Name + "-Setup-" + version.ToString(3) + ".exe";

        /// <summary>"1.2.3" or "v1.2.3", compared as numbers (0.1.10 is newer than 0.1.9). Null if it is neither.</summary>
        public static Version ParseVersion(string text)
        {
            var m = Regex.Match(text ?? "", @"^v?(\d{1,6})\.(\d{1,6})\.(\d{1,6})$");
            return m.Success
                ? new Version(int.Parse(m.Groups[1].Value), int.Parse(m.Groups[2].Value), int.Parse(m.Groups[3].Value))
                : null;
        }

        public static bool IsNewer(Release release, string installed) =>
            release != null && release.Version > ParseVersion(installed);

        /// <summary>
        /// The answer of GitHub's "latest release". Null for a draft or a pre-release.
        /// Throws <see cref="UserError"/> when the answer cannot be used.
        /// </summary>
        public static Release Parse(Stream json, UpdateSource source)
        {
            ReleaseDto dto;
            try { dto = (ReleaseDto)new DataContractJsonSerializer(typeof(ReleaseDto)).ReadObject(json); }
            catch (Exception ex) when (ex is SerializationException || ex is FormatException || ex is OverflowException)
            {
                throw new UserError(Strings.UpdateBadAnswer, ex);
            }

            if (dto == null) throw new UserError(Strings.UpdateBadAnswer);
            if (dto.Draft || dto.Prerelease) return null;
            var version = ParseVersion(dto.TagName) ?? throw new UserError(Strings.UpdateBadAnswer);
            var release = new Release { Version = version, Notes = (dto.Body ?? "").Trim(), FileName = SetupName(version) };

            var asset = dto.Assets?.FirstOrDefault(a => a != null && a.Name == release.FileName);
            if (asset == null) return release; // announced, but there is nothing to install (Download says so)
            release.Url = asset.Url;
            release.Size = asset.Size;
            var digest = Regex.Match(asset.Digest ?? "", "^sha256:([0-9a-fA-F]{64})$");
            if (digest.Success) release.Sha256 = digest.Groups[1].Value.ToLowerInvariant();
            return release;
        }

        /// <summary>The latest release; null when there is none yet (no repository, no release: 404).</summary>
        public static async Task<Release> Check(UpdateSource source, CancellationToken cancel)
        {
            using (var timeout = CancellationTokenSource.CreateLinkedTokenSource(cancel))
            using (var client = Client())
            {
                timeout.CancelAfter(CheckTimeout);
                try
                {
                    using (var response = await client.GetAsync(source.LatestUrl, timeout.Token).ConfigureAwait(false))
                    {
                        if (response.StatusCode == HttpStatusCode.NotFound) return null;
                        if (!response.IsSuccessStatusCode)
                            throw new UserError(string.Format(Strings.UpdateServerFormat, (int)response.StatusCode));
                        using (var body = new MemoryStream(await response.Content.ReadAsByteArrayAsync().ConfigureAwait(false)))
                            return Parse(body, source);
                    }
                }
                catch (HttpRequestException ex) { throw new UserError(Strings.UpdateOffline, ex); }
                catch (OperationCanceledException ex) when (!cancel.IsCancellationRequested)
                {
                    throw new UserError(Strings.UpdateOffline, ex);
                }
            }
        }

        /// <summary>
        /// Downloads the setup file under a temporary name and keeps it only when its size and SHA-256 are the
        /// ones of the release. Anything else is deleted and reported. Returns the file's path.
        /// </summary>
        public static async Task<string> Download(Release release, UpdateSource source, string folder,
            IProgress<int> percent, CancellationToken cancel)
        {
            if (release.Url == null) throw new UserError(string.Format(Strings.UpdateNoSetupFormat, release.FileName));
            if (!source.Allows(release.Url)) throw new UserError(Strings.UpdateBadAddress);
            if (release.Sha256 == null) throw new UserError(Strings.UpdateNoDigest);
            if (release.Size <= 0 || release.Size > MaxSize) throw new UserError(Strings.UpdateMismatch);

            Directory.CreateDirectory(folder);
            var target = Path.Combine(folder, release.FileName);
            var part = target + ".part";
            File.Delete(target);
            try
            {
                using (var stall = CancellationTokenSource.CreateLinkedTokenSource(cancel))
                using (var client = Client())
                {
                    stall.CancelAfter(StallTimeout);
                    try
                    {
                        using (var response = await client.GetAsync(release.Url, HttpCompletionOption.ResponseHeadersRead,
                                   stall.Token).ConfigureAwait(false))
                        {
                            // GitHub redirects to its file host; that hop must stay encrypted too.
                            if (response.RequestMessage.RequestUri.Scheme != new Uri(source.DownloadPrefix).Scheme)
                                throw new UserError(Strings.UpdateBadAddress);
                            if (!response.IsSuccessStatusCode)
                                throw new UserError(string.Format(Strings.UpdateServerFormat, (int)response.StatusCode));

                            // On .NET Framework a pending read ignores the token; closing the response ends it.
                            using (stall.Token.Register(response.Dispose))
                            using (var input = await response.Content.ReadAsStreamAsync().ConfigureAwait(false))
                            using (var output = new FileStream(part, FileMode.Create, FileAccess.Write, FileShare.None))
                            {
                                var buffer = new byte[81920];
                                long total = 0;
                                var shown = -1;
                                int read;
                                while ((read = await input.ReadAsync(buffer, 0, buffer.Length, stall.Token).ConfigureAwait(false)) > 0)
                                {
                                    stall.CancelAfter(StallTimeout);
                                    total += read;
                                    if (total > release.Size) throw new UserError(Strings.UpdateMismatch);
                                    output.Write(buffer, 0, read);
                                    var now = (int)(total * 100 / release.Size);
                                    if (now != shown) percent?.Report(shown = now);
                                }
                            }
                        }
                    }
                    catch (Exception ex) when (ex is HttpRequestException || ex is IOException || ex is WebException ||
                                               ex is ObjectDisposedException || ex is OperationCanceledException)
                    {
                        cancel.ThrowIfCancellationRequested();
                        // A full disk is not a network problem; say what happened.
                        if (ex is IOException && !stall.IsCancellationRequested) throw new UserError(string.Format(Strings.UpdateWriteFormat, ex.Message), ex);
                        throw new UserError(Strings.UpdateOffline, ex);
                    }
                }

                cancel.ThrowIfCancellationRequested();
                using (var file = File.OpenRead(part))
                    if (!Matches(file, release)) throw new UserError(Strings.UpdateMismatch);
                File.Move(part, target);
                return target;
            }
            finally
            {
                if (File.Exists(part)) File.Delete(part);
            }
        }

        /// <summary>True if the stream (from its start) has the size and SHA-256 of the release.</summary>
        public static bool Matches(Stream file, Release release)
        {
            if (release.Sha256 == null || file.Length != release.Size) return false;
            file.Position = 0;
            using (var sha = SHA256.Create())
                return BitConverter.ToString(sha.ComputeHash(file)).Replace("-", "").ToLowerInvariant() == release.Sha256;
        }

        private static HttpClient Client()
        {
            var client = new HttpClient { Timeout = Timeout.InfiniteTimeSpan }; // the callers time out themselves
            client.DefaultRequestHeaders.Add("User-Agent", Product.Name + "/" + Product.Version); // GitHub requires one
            client.DefaultRequestHeaders.Add("Accept", "application/vnd.github+json");
            return client;
        }

        [DataContract]
        private sealed class ReleaseDto
        {
            [DataMember(Name = "tag_name")] public string TagName = null;
            [DataMember(Name = "body")] public string Body = null;
            [DataMember(Name = "draft")] public bool Draft = false;
            [DataMember(Name = "prerelease")] public bool Prerelease = false;
            [DataMember(Name = "assets")] public List<AssetDto> Assets = null;
        }

        [DataContract]
        private sealed class AssetDto
        {
            [DataMember(Name = "name")] public string Name = null;
            [DataMember(Name = "browser_download_url")] public string Url = null;
            [DataMember(Name = "size")] public long Size = 0;
            [DataMember(Name = "digest")] public string Digest = null;
        }
    }
}
