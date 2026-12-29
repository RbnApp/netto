using System;
using System.IO;
using System.Net;
using System.Net.Sockets;
using System.Security.Cryptography;
using System.Text;
using System.Threading;
using System.Threading.Tasks;
using Netto.Core;
using Xunit;

namespace Netto.Tests
{
    public class UpdateTests
    {
        private const string Prefix = "https://github.com/RbnApp/netto/releases/download/";
        private static readonly byte[] Setup = Encoding.ASCII.GetBytes("not really a setup file");

        private static string Hash(byte[] data)
        {
            using (var sha = SHA256.Create())
                return BitConverter.ToString(sha.ComputeHash(data)).Replace("-", "").ToLowerInvariant();
        }

        private static string Json(string tag, string url, string digest, bool draft = false, bool pre = false) =>
            "{\"tag_name\":\"" + tag + "\",\"draft\":" + (draft ? "true" : "false") + ",\"prerelease\":" + (pre ? "true" : "false") +
            ",\"body\":\"- Yenilik\\r\\n\",\"extra\":{\"a\":1},\"assets\":[" +
            "{\"name\":\"baska.txt\",\"size\":1,\"browser_download_url\":\"x\",\"digest\":null}," +
            "{\"name\":\"Netto-Setup-9.0.0.exe\",\"size\":" + Setup.Length + ",\"browser_download_url\":\"" + url + "\"" +
            (digest == null ? "" : ",\"digest\":\"" + digest + "\"") + "}]}";

        private static Release Parse(string json) =>
            Update.Parse(new MemoryStream(Encoding.UTF8.GetBytes(json)), UpdateSource.Default);

        [Theory]
        [InlineData("v0.1.10", "0.1.9", true)]
        [InlineData("v0.2.0", "0.1.10", true)]
        [InlineData("1.0.0", "0.9.9", true)]
        [InlineData("v0.1.0", "0.1.0", false)]
        [InlineData("v0.1.9", "0.1.10", false)]
        public void Versions_are_compared_as_numbers(string tag, string installed, bool newer) =>
            Assert.Equal(newer, Update.IsNewer(new Release { Version = Update.ParseVersion(tag) }, installed));

        [Theory]
        [InlineData(null)]
        [InlineData("")]
        [InlineData("v1.2")]
        [InlineData("v1.2.3-beta")]
        [InlineData("sürüm 1.2.3")]
        [InlineData("1.2.99999999999")]
        public void Other_tags_are_not_versions(string tag) => Assert.Null(Update.ParseVersion(tag));

        [Fact]
        public void Release_answer_is_read()
        {
            var hash = Hash(Setup);
            var r = Parse(Json("v9.0.0", Prefix + "v9.0.0/Netto-Setup-9.0.0.exe", "sha256:" + hash.ToUpperInvariant()));
            Assert.Equal(new Version(9, 0, 0), r.Version);
            Assert.Equal("- Yenilik", r.Notes);
            Assert.Equal("Netto-Setup-9.0.0.exe", r.FileName);
            Assert.Equal(Prefix + "v9.0.0/Netto-Setup-9.0.0.exe", r.Url);
            Assert.Equal(Setup.Length, r.Size);
            Assert.Equal(hash, r.Sha256);
        }

        [Fact]
        public void Drafts_and_prereleases_do_not_count()
        {
            Assert.Null(Parse(Json("v9.0.0", "x", null, draft: true)));
            Assert.Null(Parse(Json("v9.0.0", "x", null, pre: true)));
        }

        [Theory]
        [InlineData("")]
        [InlineData("<html>")]
        [InlineData("{}")]
        [InlineData("{\"tag_name\":\"latest\"}")]
        public void Unusable_answer_is_a_plain_message(string json) =>
            Assert.Equal(Strings.UpdateBadAnswer, Assert.Throws<UserError>(() => Parse(json)).Message);

        [Fact]
        public void Real_builds_look_only_at_the_projects_releases()
        {
            var s = UpdateSource.Default;
            Assert.Equal("https://api.github.com/repos/RbnApp/netto/releases/latest", s.LatestUrl);
            Assert.True(s.Allows(Prefix + "v1.0.0/Netto-Setup-1.0.0.exe"));
        }

        [Theory]
        [InlineData(null)]
        [InlineData("Netto-Setup-9.0.0.exe")]
        [InlineData("http://github.com/RbnApp/netto/releases/download/v9.0.0/Netto-Setup-9.0.0.exe")]
        [InlineData("https://github.com/baska/netto/releases/download/v9.0.0/Netto-Setup-9.0.0.exe")]
        [InlineData("https://github.com.example.com/RbnApp/netto/releases/download/v9.0.0/a.exe")]
        [InlineData("https://github.com@example.com/RbnApp/netto/releases/download/v9.0.0/a.exe")]
        [InlineData("https://github.com/RbnApp/netto/releases/download/../../../../baska/a.exe")]
        [InlineData("https://github.com/RbnApp/netto/releases/download/%2e%2e/%2e%2e/%2e%2e/%2e%2e/baska/a.exe")]
        public void Other_addresses_are_refused(string url) => Assert.False(UpdateSource.Default.Allows(url));

        [Fact]
        public async Task No_release_yet_is_not_an_error()
        {
            using (var server = new FakeServer("404 Not Found", new byte[0]))
                Assert.Null(await Update.Check(server.Source, CancellationToken.None));
        }

        [Fact]
        public async Task Server_refusal_and_no_network_are_plain_messages()
        {
            UpdateSource source;
            using (var server = new FakeServer("403 Forbidden", new byte[0]))
            {
                source = server.Source;
                var refused = await Assert.ThrowsAsync<UserError>(() => Update.Check(source, CancellationToken.None));
                Assert.Equal(string.Format(Strings.UpdateServerFormat, 403), refused.Message);
            }
            // Nothing listens there any more.
            var offline = await Assert.ThrowsAsync<UserError>(() => Update.Check(source, CancellationToken.None));
            Assert.Equal(Strings.UpdateOffline, offline.Message);
        }

        private static Release Served(FakeServer server, string sha256, long size) => new Release
        {
            Version = new Version(9, 0, 0), FileName = "Netto-Setup-9.0.0.exe",
            Url = server.Source.DownloadPrefix + "file", Sha256 = sha256, Size = size
        };

        [Fact]
        public async Task Matching_file_is_kept()
        {
            using (var t = new TempFolder())
            using (var server = new FakeServer("200 OK", Setup))
            {
                var path = await Update.Download(Served(server, Hash(Setup), Setup.Length), server.Source, t.Path,
                    null, CancellationToken.None);
                Assert.Equal(Setup, File.ReadAllBytes(path));
                Assert.Single(Directory.GetFiles(t.Path));
            }
        }

        [Theory]
        [InlineData(true, 0)]   // another digest
        [InlineData(false, 1)]  // shorter than announced
        [InlineData(false, -1)] // longer than announced
        public async Task Wrong_file_is_deleted(bool otherDigest, int sizeOff)
        {
            using (var t = new TempFolder())
            using (var server = new FakeServer("200 OK", Setup))
            {
                var release = Served(server, otherDigest ? new string('0', 64) : Hash(Setup), Setup.Length + sizeOff);
                var error = await Assert.ThrowsAsync<UserError>(
                    () => Update.Download(release, server.Source, t.Path, null, CancellationToken.None));
                Assert.Equal(Strings.UpdateMismatch, error.Message);
                Assert.Empty(Directory.GetFiles(t.Path));
            }
        }

        [Fact]
        public async Task Without_digest_or_from_elsewhere_nothing_is_downloaded()
        {
            using (var t = new TempFolder())
            using (var server = new FakeServer("200 OK", Setup))
            {
                var noDigest = Served(server, null, Setup.Length);
                Assert.Equal(Strings.UpdateNoDigest, (await Assert.ThrowsAsync<UserError>(
                    () => Update.Download(noDigest, server.Source, t.Path, null, CancellationToken.None))).Message);

                var elsewhere = Served(server, Hash(Setup), Setup.Length);
                Assert.Equal(Strings.UpdateBadAddress, (await Assert.ThrowsAsync<UserError>(
                    () => Update.Download(elsewhere, UpdateSource.Default, t.Path, null, CancellationToken.None))).Message);

                Assert.Equal(0, server.Requests);
                Assert.Empty(Directory.GetFiles(t.Path));
            }
        }

        [Theory]
        [InlineData("md5:abc")]
        [InlineData("sha256:1234")]
        [InlineData(null)]
        public void Unreadable_digest_counts_as_none(string digest) =>
            Assert.Null(Parse(Json("v9.0.0", Prefix + "v9.0.0/Netto-Setup-9.0.0.exe", digest)).Sha256);

        [Fact]
        public async Task Cancelling_a_stalled_download_leaves_nothing()
        {
            using (var t = new TempFolder())
            using (var server = new FakeServer("200 OK", Setup, stall: true))
            using (var cancel = new CancellationTokenSource(500))
            {
                await Assert.ThrowsAnyAsync<OperationCanceledException>(() => Update.Download(
                    Served(server, Hash(Setup), Setup.Length), server.Source, t.Path, null, cancel.Token));
                Assert.Empty(Directory.GetFiles(t.Path));
            }
        }

        /// <summary>A local stand-in for GitHub: every request gets the same answer.</summary>
        private sealed class FakeServer : IDisposable
        {
            private readonly TcpListener _listener = new TcpListener(IPAddress.Loopback, 0);
            private readonly ManualResetEventSlim _closed = new ManualResetEventSlim();
            public int Requests;

            public UpdateSource Source { get; }

            public FakeServer(string status, byte[] body, bool stall = false)
            {
                _listener.Start();
                var root = "http://127.0.0.1:" + ((IPEndPoint)_listener.LocalEndpoint).Port + "/";
                Source = new UpdateSource(root + "latest", root);
                new Thread(() =>
                {
                    try
                    {
                        while (true)
                            using (var client = _listener.AcceptTcpClient())
                            {
                                var stream = client.GetStream();
                                stream.Read(new byte[4096], 0, 4096);
                                Interlocked.Increment(ref Requests);
                                var head = Encoding.ASCII.GetBytes("HTTP/1.1 " + status + "\r\nContent-Length: " + body.Length +
                                                                   "\r\nConnection: close\r\n\r\n");
                                stream.Write(head, 0, head.Length);
                                stream.Write(body, 0, stall ? body.Length / 2 : body.Length);
                                if (stall) _closed.Wait(10000);
                            }
                    }
                    catch (Exception ex) when (ex is SocketException || ex is IOException || ex is InvalidOperationException) { }
                }) { IsBackground = true }.Start();
            }

            public void Dispose()
            {
                _closed.Set();
                _listener.Stop();
            }
        }
    }
}
