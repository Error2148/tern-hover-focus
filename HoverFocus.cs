using System;
using System.Diagnostics;
using System.Management;
using System.Runtime.InteropServices;
using System.Threading;

internal static class HoverFocus
{
    [StructLayout(LayoutKind.Sequential)]
    private struct Point
    {
        public int X, Y;
    }

    private const uint GA_ROOT = 2;
    private const uint GW_OWNER = 4;
    private const int VK_LBUTTON = 1, VK_RBUTTON = 2, VK_MBUTTON = 4, VK_XBUTTON1 = 5, VK_XBUTTON2 = 6;

    [DllImport("user32.dll")]
    private static extern bool GetPhysicalCursorPos(out Point point);
    [DllImport("user32.dll")]
    private static extern IntPtr WindowFromPhysicalPoint(Point point);
    [DllImport("user32.dll")]
    private static extern IntPtr GetAncestor(IntPtr window, uint flags);
    [DllImport("user32.dll")]
    private static extern IntPtr GetWindow(IntPtr window, uint command);
    [DllImport("user32.dll")]
    private static extern uint GetWindowThreadProcessId(IntPtr window, out int processId);
    [DllImport("user32.dll")]
    private static extern short GetAsyncKeyState(int button);
    [DllImport("user32.dll")]
    private static extern IntPtr GetForegroundWindow();
    [DllImport("user32.dll")]
    private static extern bool SetForegroundWindow(IntPtr window);

    private static bool MouseButtonDown()
    {
        return GetAsyncKeyState(VK_LBUTTON) < 0 || GetAsyncKeyState(VK_RBUTTON) < 0 ||
               GetAsyncKeyState(VK_MBUTTON) < 0 || GetAsyncKeyState(VK_XBUTTON1) < 0 ||
               GetAsyncKeyState(VK_XBUTTON2) < 0;
    }

    private static void Watch(int ternPid)
    {
        Point previous = new Point();
        IntPtr previousWindow = IntPtr.Zero;
        bool initialized = false;
        for (;; Thread.Sleep(15))
        {
            Point point;
            if (!GetPhysicalCursorPos(out point))
            {
                initialized = false;
                continue;
            }
            if (initialized && point.X == previous.X && point.Y == previous.Y) continue;

            // Use physical coordinates for both calls, including across mixed-DPI displays.
            IntPtr window = GetAncestor(WindowFromPhysicalPoint(point), GA_ROOT);
            bool entered = initialized && window != previousWindow;
            // Consume the transition even on a drag or a denied activation. Never
            // fight Alt+Tab while the pointer remains over the same window.
            previous = point;
            previousWindow = window;
            initialized = true;
            if (!entered || window == IntPtr.Zero) continue;

            int pid;
            GetWindowThreadProcessId(window, out pid);
            if (pid != ternPid || GetWindow(window, GW_OWNER) != IntPtr.Zero) continue;
            if (window != GetForegroundWindow() && !MouseButtonDown())
                SetForegroundWindow(window);
        }
    }

    private static void Run(int ternPid)
    {
        // Window plugins have one VM per window. If several windows share a
        // process, only one worker samples; the next takes over when it closes.
        using (var owner = new Mutex(false, @"Local\TernHoverFocus-" + ternPid))
        {
            try { owner.WaitOne(); }
            catch (AbandonedMutexException) { /* The previous worker exited. */ }
            Watch(ternPid);
        }
    }

    private static int Main()
    {
        int parent;
        using (var self = Process.GetCurrentProcess())
        using (var info = new ManagementObject("Win32_Process.Handle='" + self.Id + "'"))
            parent = (int)(uint)info["ParentProcessId"];
        using (var app = Process.GetProcessById(parent))
        {
            if (!string.Equals(app.ProcessName, "tern", StringComparison.OrdinalIgnoreCase))
            {
                Console.Error.WriteLine("Start Hover Focus from the Tern window plugin.");
                return 1;
            }
        }

        // Tern closes this pipe on window close too, when unload does not run.
        var watcher = new Thread(() => Run(parent)) { IsBackground = true };
        watcher.Start();
        Console.ReadLine();
        return 0;
    }
}
