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

    private const int RetryIntervalMs = 75;
    private const int RetryWindowMs = 1500;
    private const uint GA_ROOT = 2;
    private const uint GW_OWNER = 4;
    private const uint LSFW_LOCK = 1, LSFW_UNLOCK = 2;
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
    private static extern bool LockSetForegroundWindow(uint action);
    [DllImport("user32.dll")]
    private static extern bool SetForegroundWindow(IntPtr window);

    private static bool MouseButtonDown()
    {
        return GetAsyncKeyState(VK_LBUTTON) < 0 || GetAsyncKeyState(VK_RBUTTON) < 0 ||
               GetAsyncKeyState(VK_MBUTTON) < 0 || GetAsyncKeyState(VK_XBUTTON1) < 0 ||
               GetAsyncKeyState(VK_XBUTTON2) < 0;
    }

    private static bool IsTernWindow(IntPtr window, int ternPid)
    {
        int pid;
        GetWindowThreadProcessId(window, out pid);
        return pid == ternPid && GetWindow(window, GW_OWNER) == IntPtr.Zero;
    }

    private static bool TryActivate(IntPtr window)
    {
        // A rejected activation can leave the taskbar red even after FLASHW_STOP.
        // Probe the foreground lock and release only our own, before activating.
        if (!LockSetForegroundWindow(LSFW_LOCK)) return false;
        if (!LockSetForegroundWindow(LSFW_UNLOCK)) return false;
        return SetForegroundWindow(window);
    }

    private static void Watch(int ternPid)
    {
        Point previous = new Point();
        bool initialized = false;
        IntPtr pending = IntPtr.Zero, retryForeground = IntPtr.Zero;
        int firstAttempt = 0, lastAttempt = 0;
        for (;; Thread.Sleep(15))
        {
            Point point;
            if (!GetPhysicalCursorPos(out point))
            {
                initialized = false;
                pending = IntPtr.Zero;
                continue;
            }

            bool moved = initialized && (point.X != previous.X || point.Y != previous.Y);
            previous = point;
            initialized = true;
            if (!moved && pending == IntPtr.Zero) continue;

            // Recheck the actual hit even when still: another window can cover Tern.
            IntPtr window = GetAncestor(WindowFromPhysicalPoint(point), GA_ROOT);
            IntPtr foreground = GetForegroundWindow();
            int now = Environment.TickCount;
            if (window != pending || foreground != retryForeground ||
                unchecked(now - firstAttempt) >= RetryWindowMs)
                pending = IntPtr.Zero;

            // Only a denied request can retry without new mouse movement.
            if (!moved && pending == IntPtr.Zero) continue;
            if (window == IntPtr.Zero || window == foreground ||
                !IsTernWindow(window, ternPid) || MouseButtonDown())
            {
                pending = IntPtr.Zero;
                continue;
            }

            if (pending == IntPtr.Zero)
            {
                firstAttempt = now;
                retryForeground = foreground;
            }
            else if (unchecked(now - lastAttempt) < RetryIntervalMs) continue;

            lastAttempt = now;
            pending = TryActivate(window) ? IntPtr.Zero : window;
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
