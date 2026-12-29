using System;
using System.Diagnostics;
using System.IO;
using System.Linq;
using System.Threading;
using System.Threading.Tasks;
using System.Windows;
using System.Windows.Interop;
using Netto.Core;

namespace Netto
{
    /// <summary>
    /// The one place that drives an update: check, download, back up the ledger, hand over to the setup file.
    /// The main window's update bar and the settings tab only show its state. UI thread only.
    /// </summary>
    public sealed class Updater
    {
        /// <summary>Target version of an update that was started; read at the next start.</summary>
        private const string PendingFile = "update-pending.txt";

        private readonly Database _db;
        private readonly UpdateSource _source = UpdateSource.Default;
        private readonly string _dataArgument; // the --data folder to reopen with, or null
        private CancellationTokenSource _download;
        private bool _checking;

        public Updater(Database db, string dataArgument)
        {
            _db = db;
            _dataArgument = dataArgument;
        }

        public event Action Changed;

        /// <summary>A newer release than the installed one, or null.</summary>
        public Release Available { get; private set; }

        /// <summary>Result of the last check as shown in the settings; empty before the first one.</summary>
        public string LastResult { get; private set; } = "";

        public bool Downloading => _download != null;
        public int Percent { get; private set; }

        /// <summary>Removes what an earlier update left behind and tells if it did not finish.</summary>
        public void ReportUnfinished()
        {
            var marker = Path.Combine(_db.Folder, PendingFile);
            string target = null;
            try
            {
                if (File.Exists(marker))
                {
                    target = File.ReadAllText(marker).Trim();
                    File.Delete(marker);
                }
            }
            catch (Exception ex) when (ex is IOException || ex is UnauthorizedAccessException) { Log.Write(ex); }

            // Right after an update the setup that started us may still be running from this folder;
            // then it stays until the next start.
            try { if (Directory.Exists(DownloadFolder)) Directory.Delete(DownloadFolder, true); }
            catch (Exception ex) when (ex is IOException || ex is UnauthorizedAccessException) { }

            var version = Update.ParseVersion(target);
            if (version != null && version > Update.ParseVersion(Product.Version))
                Messages.Info(string.Format(Strings.UpdateUnfinishedFormat, target, Product.Version));
        }

        /// <param name="manual">Asked by the user: problems are shown. At start-up they stay silent.</param>
        public async Task Check(bool manual)
        {
            if (_checking || Downloading) return;
            _checking = true;
            var when = DateTime.Now.ToString("g");
            try
            {
                var release = await Update.Check(_source, CancellationToken.None);
                Available = Update.IsNewer(release, Product.Version) ? release : null;
                var result = Available != null ? string.Format(Strings.UpdateFoundFormat, Available.Version.ToString(3))
                    : release != null ? Strings.UpToDate : Strings.UpdateNoRelease;
                LastResult = string.Format(Strings.UpdateCheckedFormat, when, result);
                if (manual && Available == null) Messages.Info(result);
            }
            catch (Exception ex)
            {
                var message = ex is UserError ? ex.Message : Strings.OperationFailed;
                LastResult = string.Format(Strings.UpdateCheckedFormat, when, message);
                if (!(ex is UserError)) Log.Write(ex);
                if (manual) Messages.Info(message);
            }
            finally
            {
                _checking = false;
                Changed?.Invoke();
            }
        }

        public void CancelDownload() => _download?.Cancel();

        /// <summary>Downloads the available release, checks it and installs it. The program closes on success.</summary>
        public async Task Install()
        {
            var release = Available;
            if (release == null || Downloading) return;
            if (!CanStart()) return;

            _download = new CancellationTokenSource();
            Percent = 0;
            Changed?.Invoke();
            string setup = null;
            Exception error = null;
            try
            {
                var progress = new Progress<int>(p => { Percent = p; if (Downloading) Changed?.Invoke(); });
                setup = await Update.Download(release, _source, DownloadFolder, progress, _download.Token);
            }
            catch (OperationCanceledException) { }
            catch (Exception ex) { error = ex; }
            finally
            {
                _download.Dispose();
                _download = null;
                Changed?.Invoke();
            }

            // Shown only now, so the bar behind the message no longer says "downloading".
            if (error != null) Messages.Error(error);
            // A form may have been opened while the file was coming in.
            if (setup != null && CanStart()) Messages.Try(() => Run(setup, release));
        }

        private string DownloadFolder => Path.Combine(_db.Folder, "update");

        /// <summary>Not from a copy the setup did not install, and never over an open form or file window.</summary>
        private static bool CanStart()
        {
            var folder = AppDomain.CurrentDomain.BaseDirectory;
            if (!File.Exists(Path.Combine(folder, "unins000.exe")))
            {
                Messages.Info(Strings.UpdateNotInstalled);
                return false;
            }
            var app = Application.Current;
            if (ComponentDispatcher.IsThreadModal || app.Windows.OfType<Window>().Any(w => w != app.MainWindow && w.IsVisible))
            {
                Messages.Info(Strings.UpdateCloseForms);
                return false;
            }
            return true;
        }

        private void Run(string setup, Release release)
        {
            // No copy of the ledger, no update.
            try { Backup.Create(_db, Backup.AutomaticPath(_db, "before-app-update-v" + Product.Version)); }
            catch (Exception ex) { throw new UserError(string.Format(Strings.UpdateBackupFailedFormat, ex.Message), ex); }

            var exe = Process.GetCurrentProcess().MainModule.FileName;
            var log = Path.Combine(_db.Folder, "logs", "update-setup.log");
            Directory.CreateDirectory(Path.GetDirectoryName(log));
            var arguments = "/SILENT /SUPPRESSMSGBOXES /NORESTART /NOCLOSEAPPLICATIONS /SP- /UPDATE=1" +
                            " /WAITPID=" + Process.GetCurrentProcess().Id +
                            " /APPEXE=" + Quote(exe) +
                            " /DIR=" + Quote(Path.GetDirectoryName(exe)) +
                            " /LOG=" + Quote(log) +
                            (_dataArgument == null ? "" : " /DATADIR=" + Quote(_db.Folder));

            var marker = Path.Combine(_db.Folder, PendingFile);
            // Held open for reading only, so the checked file cannot be swapped before it starts.
            using (var file = new FileStream(setup, FileMode.Open, FileAccess.Read, FileShare.Read))
            {
                if (!Update.Matches(file, release)) throw new UserError(Strings.UpdateMismatch);
                File.WriteAllText(marker, release.Version.ToString(3));
                try { Process.Start(new ProcessStartInfo(setup, arguments) { UseShellExecute = false }).Dispose(); }
                catch
                {
                    File.Delete(marker);
                    throw;
                }
            }
            Application.Current.Shutdown();
        }

        /// <summary>A path as one argument. A trailing backslash would escape the closing quote.</summary>
        private static string Quote(string path) => "\"" + (path.EndsWith("\\") ? path + "." : path) + "\"";
    }
}
