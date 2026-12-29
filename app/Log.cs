using System;
using System.IO;

namespace Netto
{
    /// <summary>Error log: data folder\logs\error.log.</summary>
    public static class Log
    {
        public static string Folder { get; set; }

        public static void Write(Exception ex)
        {
            if (Folder == null) return;
            try
            {
                Directory.CreateDirectory(Folder);
                File.AppendAllText(Path.Combine(Folder, "error.log"),
                    DateTime.Now.ToString("yyyy-MM-dd HH:mm:ss") + " " + ex + Environment.NewLine);
            }
            catch (IOException) { }
            catch (UnauthorizedAccessException) { }
        }
    }
}
