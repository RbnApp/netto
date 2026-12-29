using System;
using System.IO;
using Microsoft.Data.Sqlite;

namespace Netto.Core
{
    /// <summary>Backup and restore through SQLite's backup API (not a raw file copy).</summary>
    public static class Backup
    {
        private static readonly string[] SideFiles = { "-wal", "-shm", "-journal" };

        internal static string AutomaticPath(Database db, string prefix)
        {
            var folder = Path.Combine(db.Folder, "backups");
            Directory.CreateDirectory(folder);
            return Path.Combine(folder, prefix + "-" + DateTime.Now.ToString("yyyyMMdd-HHmmss-fff") + ".db");
        }

        /// <summary>Writes a consistent single-file copy of the ledger.</summary>
        public static void Create(Database db, string target)
        {
            target = Path.GetFullPath(target);
            if (SameFile(target, db.FilePath)) throw new UserError(Strings.BackupOverLiveFile);
            var temp = target + ".writing";
            Remove(temp);
            try
            {
                using (var source = db.Connect())
                using (var copy = Database.Connect(temp, SqliteOpenMode.ReadWriteCreate))
                {
                    source.BackupDatabase(copy);
                    using (var cmd = Database.Command(copy, "PRAGMA journal_mode=DELETE")) cmd.ExecuteNonQuery();
                }
                Remove(target);
                File.Move(temp, target);
            }
            finally { Remove(temp); }
        }

        /// <summary>Throws <see cref="UserError"/> if the file is not a usable backup. Never changes it.</summary>
        public static void Validate(Database db, string source) => WithCandidate(db, source, _ => { });

        /// <summary>Validates, saves the current ledger under backups\, then replaces its content.</summary>
        /// <returns>Path of the automatic copy.</returns>
        public static string Restore(Database db, string source)
        {
            string previous = null;
            WithCandidate(db, source, candidate =>
            {
                previous = AutomaticPath(db, "before-restore");
                Create(db, previous);
                try
                {
                    using (var live = db.Connect())
                    {
                        candidate.BackupDatabase(live);
                        using (var cmd = Database.Command(live, "PRAGMA journal_mode=DELETE")) cmd.ExecuteNonQuery();
                        Migrations.Apply(live, Migrations.Steps);
                    }
                }
                catch (Exception ex)
                {
                    using (var old = Database.Connect(previous, SqliteOpenMode.ReadWrite))
                    using (var live = db.Connect()) old.BackupDatabase(live);
                    throw new UserError(string.Format(Strings.RestoreFailedFormat, ex.Message), ex);
                }
            });
            return previous;
        }

        /// <summary>Works on a private copy (with -wal/-journal if present), so WAL content is read too.</summary>
        private static void WithCandidate(Database db, string source, Action<SqliteConnection> action)
        {
            source = Path.GetFullPath(source);
            if (!File.Exists(source)) throw new UserError(Strings.BackupNotFound);
            if (SameFile(source, db.FilePath)) throw new UserError(Strings.BackupIsLiveFile);
            var folder = Path.Combine(db.Folder, "temp-" + Guid.NewGuid().ToString("N"));
            Directory.CreateDirectory(folder);
            try
            {
                var copy = Path.Combine(folder, "candidate.db");
                File.Copy(source, copy);
                foreach (var suffix in new[] { "-wal", "-journal" })
                    if (File.Exists(source + suffix)) File.Copy(source + suffix, copy + suffix);
                File.SetAttributes(copy, FileAttributes.Normal);

                SqliteConnection c = null;
                try
                {
                    try
                    {
                        c = Database.Connect(copy, SqliteOpenMode.ReadWrite);
                        Check(c);
                    }
                    catch (SqliteException ex)
                    {
                        throw new UserError(string.Format(Strings.NotABackupFormat, Product.Name), ex);
                    }
                    action(c);
                }
                finally { c?.Dispose(); }
            }
            finally
            {
                try { Directory.Delete(folder, true); } catch (IOException) { } catch (UnauthorizedAccessException) { }
            }
        }

        private static void Check(SqliteConnection c)
        {
            using (var cmd = Database.Command(c, "PRAGMA integrity_check"))
                if (!string.Equals(cmd.ExecuteScalar() as string, "ok", StringComparison.OrdinalIgnoreCase))
                    throw new UserError(Strings.BackupCorrupt);
            var version = Migrations.Version(c);
            if (version < 1) throw new UserError(string.Format(Strings.NotABackupFormat, Product.Name));
            if (version > Migrations.Current) throw new UserError(string.Format(Strings.BackupNewerFormat, Product.Name));
            // These fail if an expected table or column is missing. Columns added later are only required from
            // the schema version that has them, so older backups are accepted (and migrated after restoring).
            foreach (var sql in new[]
            {
                version >= 2 ? "SELECT in_profit FROM category LIMIT 0" : "SELECT 1",
                version >= 2 ? "SELECT spread_start, spread_months FROM entry LIMIT 0" : "SELECT 1",
                version >= 4 ? "SELECT filament FROM category LIMIT 0" : "SELECT 1",
                version >= 4 ? "SELECT id, entry_id, owns_entry FROM filament_purchase LIMIT 0" : "SELECT 1",
                version >= 4 ? "SELECT id, date, spools, kind FROM filament_move LIMIT 0" : "SELECT 1",
                version >= 5 ? "SELECT spools, spool_grams, note FROM filament_purchase LIMIT 0" : "SELECT 1",
                "SELECT id, name, kind, active FROM category LIMIT 0",
                "SELECT id, name, commission_bp, active FROM marketplace LIMIT 0",
                "SELECT id, date, kind, category_id, amount, description FROM entry LIMIT 0",
                "SELECT id, date, marketplace_id, product_name, order_no, quantity, unit_price, commission_bp, shipping, other_deduction, unit_cost, status FROM sale LIMIT 0"
            })
                using (var cmd = Database.Command(c, sql)) cmd.ExecuteNonQuery();
        }

        private static bool SameFile(string a, string b) =>
            string.Equals(Path.GetFullPath(a), Path.GetFullPath(b), StringComparison.OrdinalIgnoreCase);

        private static void Remove(string path)
        {
            if (File.Exists(path)) File.Delete(path);
            foreach (var suffix in SideFiles)
                if (File.Exists(path + suffix)) File.Delete(path + suffix);
        }
    }
}
