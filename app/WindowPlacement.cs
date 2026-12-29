using System;
using System.Collections.Generic;
using System.ComponentModel;
using System.Globalization;
using System.IO;
using System.Linq;
using System.Runtime.InteropServices;
using System.Windows;
using System.Windows.Interop;

namespace Netto
{
    /// <summary>
    /// Reopens a window exactly as it was left (size, position, maximized). The setting belongs to this PC,
    /// so it lives in its own small file in the data folder, never in the ledger or its backups.
    /// Everything is in screen pixels, which keeps the size stable across monitors with different DPI.
    /// </summary>
    public static class WindowPlacement
    {
        public const string FileName = "window.txt";

        internal struct Bounds
        {
            public int Left, Top, Width, Height;
            public Bounds(int left, int top, int width, int height) { Left = left; Top = top; Width = width; Height = height; }
            public int Right => Left + Width;
            public int Bottom => Top + Height;
            public override string ToString() => Left + "," + Top + " " + Width + "x" + Height;
        }

        internal struct State
        {
            public Bounds Bounds; // the normal (not maximized) window
            public bool Maximized;
        }

        /// <summary>Call from the window's constructor. False if there is nothing usable to restore.</summary>
        public static bool Attach(Window window, string folder)
        {
            var file = Path.Combine(folder, FileName);
            var saved = Load(file);
            window.Closing += (object _, CancelEventArgs e) => { if (!e.Cancel) Save(file, window); };
            if (saved == null) return false;

            window.WindowStartupLocation = WindowStartupLocation.Manual;
            window.SourceInitialized += (_, __) => Apply(window, saved.Value); // handle exists, nothing drawn yet
            return true;
        }

        private static void Apply(Window window, State state)
        {
            var handle = new WindowInteropHelper(window).Handle;
            var b = Fit(state.Bounds, WorkAreas());
            // Twice on purpose: moving to a monitor with another DPI makes WPF rescale the first size.
            for (var i = 0; i < 2; i++)
                SetWindowPos(handle, IntPtr.Zero, b.Left, b.Top, b.Width, b.Height, NoZOrder | NoActivate);
            if (state.Maximized) window.WindowState = WindowState.Maximized;
        }

        /// <summary>Unchanged while the title bar can still be grabbed; otherwise moved (and shrunk) onto
        /// the nearest screen, e.g. after a monitor was removed or the resolution got smaller.</summary>
        internal static Bounds Fit(Bounds b, IReadOnlyList<Bounds> workAreas)
        {
            if (workAreas.Count == 0) return b;
            const int border = 16; // snapped windows reach a few invisible pixels past the screen edge
            var grabbable = workAreas.Any(a =>
                Math.Min(b.Right, a.Right) - Math.Max(b.Left, a.Left) >= Math.Min(100, b.Width) &&
                b.Top >= a.Top - border && b.Top <= a.Bottom - 40);

            var area = workAreas.OrderByDescending(a => Overlap(a, b)).ThenBy(a => Distance(a, b)).First();
            var fits = b.Width <= area.Width + 2 * border && b.Height <= area.Height + 2 * border;
            var left = workAreas.Min(a => a.Left); var top = workAreas.Min(a => a.Top);
            var spansScreens = b.Left >= left - border && b.Top >= top - border &&
                               b.Right <= workAreas.Max(a => a.Right) + border && b.Bottom <= workAreas.Max(a => a.Bottom) + border;
            if (grabbable && (fits || spansScreens)) return b;

            var width = Math.Min(b.Width, area.Width);
            var height = Math.Min(b.Height, area.Height);
            return new Bounds(
                Math.Max(area.Left, Math.Min(b.Left, area.Right - width)),
                Math.Max(area.Top, Math.Min(b.Top, area.Bottom - height)),
                width, height);
        }

        private static long Overlap(Bounds a, Bounds b) =>
            (long)Math.Max(0, Math.Min(a.Right, b.Right) - Math.Max(a.Left, b.Left)) *
            Math.Max(0, Math.Min(a.Bottom, b.Bottom) - Math.Max(a.Top, b.Top));

        private static long Distance(Bounds a, Bounds b) =>
            Math.Abs((long)a.Left + a.Width / 2 - b.Left - b.Width / 2) + Math.Abs((long)a.Top + a.Height / 2 - b.Top - b.Height / 2);

        internal static string Format(State s) => string.Join(";", new[]
        {
            "1", Number(s.Bounds.Left), Number(s.Bounds.Top), Number(s.Bounds.Width), Number(s.Bounds.Height), s.Maximized ? "1" : "0"
        });

        private static string Number(int value) => value.ToString(CultureInfo.InvariantCulture);

        internal static State? Parse(string text)
        {
            var parts = (text ?? "").Trim().Split(';');
            var n = new int[6];
            if (parts.Length != n.Length) return null;
            for (var i = 0; i < n.Length; i++)
                if (!int.TryParse(parts[i], NumberStyles.AllowLeadingSign, CultureInfo.InvariantCulture, out n[i])) return null;
            const int limit = 100000;
            if (n[0] != 1 || Math.Abs((long)n[1]) > limit || Math.Abs((long)n[2]) > limit ||
                n[3] < 1 || n[3] > limit || n[4] < 1 || n[4] > limit || n[5] < 0 || n[5] > 1) return null;
            return new State { Bounds = new Bounds(n[1], n[2], n[3], n[4]), Maximized = n[5] == 1 };
        }

        /// <summary>Never throws: a missing or damaged file simply means the default window.</summary>
        internal static State? Load(string file)
        {
            try { return File.Exists(file) && new FileInfo(file).Length < 200 ? Parse(File.ReadAllText(file)) : null; }
            catch (IOException) { return null; }
            catch (UnauthorizedAccessException) { return null; }
        }

        private static void Save(string file, Window window)
        {
            var handle = new WindowInteropHelper(window).Handle;
            var placement = new Placement { Length = Marshal.SizeOf(typeof(Placement)) };
            if (handle == IntPtr.Zero || !GetWindowPlacement(handle, ref placement)) return;

            var minimized = placement.ShowCommand == ShowMinimized;
            var maximized = placement.ShowCommand == ShowMaximized || (minimized && (placement.Flags & RestoreToMaximized) != 0);
            Rect rect;
            if (minimized || maximized)
            {
                // The remembered normal rectangle is relative to the work area, not to the screen.
                rect = placement.Normal;
                var info = new MonitorInfo { Size = Marshal.SizeOf(typeof(MonitorInfo)) };
                if (GetMonitorInfo(MonitorFromWindow(handle, NearestMonitor), ref info))
                {
                    var dx = info.Work.Left - info.Monitor.Left; var dy = info.Work.Top - info.Monitor.Top;
                    rect.Left += dx; rect.Right += dx; rect.Top += dy; rect.Bottom += dy;
                }
            }
            // The real rectangle: for a snapped window the "normal" one still has the size before snapping.
            else if (!GetWindowRect(handle, out rect)) return;

            var state = new State { Bounds = ToBounds(rect), Maximized = maximized };
            try { File.WriteAllText(file, Format(state)); }
            catch (IOException) { }
            catch (UnauthorizedAccessException) { }
        }

        private static List<Bounds> WorkAreas()
        {
            var areas = new List<Bounds>();
            EnumDisplayMonitors(IntPtr.Zero, IntPtr.Zero, (IntPtr monitor, IntPtr dc, IntPtr clip, IntPtr data) =>
            {
                var info = new MonitorInfo { Size = Marshal.SizeOf(typeof(MonitorInfo)) };
                if (GetMonitorInfo(monitor, ref info)) areas.Add(ToBounds(info.Work));
                return true;
            }, IntPtr.Zero);
            return areas;
        }

        private static Bounds ToBounds(Rect r) => new Bounds(r.Left, r.Top, r.Right - r.Left, r.Bottom - r.Top);

        // ---- Win32 ----

        private const uint NoZOrder = 0x4, NoActivate = 0x10, NearestMonitor = 2;
        private const int ShowMinimized = 2, ShowMaximized = 3, RestoreToMaximized = 2;

        [StructLayout(LayoutKind.Sequential)]
        private struct Rect { public int Left, Top, Right, Bottom; }

        [StructLayout(LayoutKind.Sequential)]
        private struct Point { public int X, Y; }

        [StructLayout(LayoutKind.Sequential)]
        private struct Placement { public int Length, Flags, ShowCommand; public Point Min, Max; public Rect Normal; }

        [StructLayout(LayoutKind.Sequential)]
        private struct MonitorInfo { public int Size; public Rect Monitor, Work; public int Flags; }

        private delegate bool MonitorProc(IntPtr monitor, IntPtr dc, IntPtr clip, IntPtr data);

        [DllImport("user32.dll")] private static extern bool SetWindowPos(IntPtr window, IntPtr after, int x, int y, int cx, int cy, uint flags);
        [DllImport("user32.dll")] private static extern bool GetWindowRect(IntPtr window, out Rect rect);
        [DllImport("user32.dll")] private static extern bool GetWindowPlacement(IntPtr window, ref Placement placement);
        [DllImport("user32.dll")] private static extern IntPtr MonitorFromWindow(IntPtr window, uint flags);
        [DllImport("user32.dll", CharSet = CharSet.Auto)] private static extern bool GetMonitorInfo(IntPtr monitor, ref MonitorInfo info);
        [DllImport("user32.dll")] private static extern bool EnumDisplayMonitors(IntPtr dc, IntPtr clip, MonitorProc callback, IntPtr data);
    }
}
