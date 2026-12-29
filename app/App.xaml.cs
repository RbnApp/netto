using System;
using System.Collections.Generic;
using System.Globalization;
using System.IO;
using System.Security.Cryptography;
using System.Text;
using System.Threading;
using System.Windows;
using System.Windows.Markup;
using Netto.Core;

namespace Netto
{
    public partial class App : Application
    {
        public static Database Db { get; private set; }
        public static Updater Updater { get; private set; }

        private Mutex _singleInstance;
        private Mutex _running; // lets the installer (AppMutex) see that the program is open

        protected override void OnStartup(StartupEventArgs e)
        {
            base.OnStartup(e);
            UseTurkish();
            DispatcherUnhandledException += (_, a) => { a.Handled = true; Messages.Error(a.Exception); };

            try
            {
                var folder = Path.GetFullPath(DataFolder(e.Args));
                if (!ClaimInstance(folder)) { Shutdown(); return; }
                Log.Folder = Path.Combine(folder, "logs");
                Db = Database.Open(folder);
                Updater = new Updater(Db, folder.Equals(Path.GetFullPath(Database.DefaultFolder), StringComparison.OrdinalIgnoreCase) ? null : folder);
                MainWindow = new MainWindow();
                MainWindow.Show();
                Updater.ReportUnfinished();
                _ = Updater.Check(manual: false); // in the background; silent without internet or release
            }
            catch (Exception ex)
            {
                Messages.Error(ex);
                Shutdown(1);
            }
        }

        /// <summary>%APPDATA%\product name unless --data &lt;folder&gt; is given.</summary>
        private static string DataFolder(IReadOnlyList<string> args)
        {
            for (var i = 0; i < args.Count; i++)
            {
                if (!string.Equals(args[i], "--data", StringComparison.OrdinalIgnoreCase)) continue;
                // A bare --data must not silently fall back to the real ledger.
                if (i + 1 >= args.Count || args[i + 1].Trim().Length == 0) throw new UserError(Strings.DataArgumentNeedsFolder);
                return args[i + 1];
            }
            return Database.DefaultFolder;
        }

        /// <summary>One program per data folder; a second start brings the first one forward.</summary>
        private bool ClaimInstance(string folder)
        {
            string name;
            using (var sha = SHA1.Create())
                name = Product.Name + "_" + BitConverter.ToString(sha.ComputeHash(
                    Encoding.UTF8.GetBytes(folder.TrimEnd('\\').ToUpperInvariant()))).Replace("-", "");

            _singleInstance = new Mutex(true, name, out var first);
            var signal = new EventWaitHandle(false, EventResetMode.AutoReset, name + "_show");
            if (!first) { signal.Set(); return false; }

            _running = new Mutex(false, Product.Name + "_Running");
            ThreadPool.RegisterWaitForSingleObject(signal, (_, __) => Dispatcher.BeginInvoke(new Action(() =>
            {
                if (MainWindow == null) return;
                if (MainWindow.WindowState == WindowState.Minimized) SystemCommands.RestoreWindow(MainWindow); // back to maximized if it was
                MainWindow.Activate();
            })), null, Timeout.Infinite, false);
            return true;
        }

        private static void UseTurkish()
        {
            Thread.CurrentThread.CurrentCulture = Thread.CurrentThread.CurrentUICulture = Money.Tr;
            CultureInfo.DefaultThreadCurrentCulture = CultureInfo.DefaultThreadCurrentUICulture = Money.Tr;
            FrameworkElement.LanguageProperty.OverrideMetadata(typeof(FrameworkElement),
                new FrameworkPropertyMetadata(XmlLanguage.GetLanguage("tr-TR")));
        }
    }
}
