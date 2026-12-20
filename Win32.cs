using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.Drawing;
using System.Runtime.InteropServices;
using System.Security.Principal;
using System.Text;
using System.Windows.Forms;

namespace SnapGrid
{
    public class WindowInfo
    {
        public IntPtr Handle { get; set; }
        public string Title { get; set; }
        public string ProcessName { get; set; }
        public Rectangle Bounds { get; set; }
        public Rectangle VisualBounds { get; set; }
        public bool IsMaximized { get; set; }
        public bool IsTopMost { get; set; }
        public Icon SmallIcon { get; set; }
    }

    public static class Win32
    {
        public const int WM_HOTKEY = 0x0312;
        public const int MOD_ALT = 0x0001;
        public const int MOD_CONTROL = 0x0002;
        public const int MOD_SHIFT = 0x0004;
        public const int MOD_NOREPEAT = 0x4000;

        public const int SW_RESTORE = 9;
        public const int SW_MAXIMIZE = 3;
        public const int SW_SHOW = 5;

        public const int GWL_STYLE = -16;
        public const int GWL_EXSTYLE = -20;

        public const uint WS_CHILD = 0x40000000;
        public const uint WS_EX_TOOLWINDOW = 0x00000080;
        public const uint WS_EX_APPWINDOW = 0x00040000;
        public const uint WS_EX_TOPMOST = 0x00000008;
        public const uint WS_EX_NOACTIVATE = 0x08000000;

        public const int DWMWA_EXTENDED_FRAME_BOUNDS = 9;
        public const int DWMWA_CLOAKED = 14;

        public static readonly IntPtr HWND_TOPMOST = new IntPtr(-1);
        public static readonly IntPtr HWND_NOTOPMOST = new IntPtr(-2);
        public static readonly IntPtr HWND_TOP = new IntPtr(0);

        public const uint SWP_NOSIZE = 0x0001;
        public const uint SWP_NOMOVE = 0x0002;
        public const uint SWP_NOZORDER = 0x0004;
        public const uint SWP_NOACTIVATE = 0x0010;
        public const uint SWP_SHOWWINDOW = 0x0040;
        public const uint SWP_FRAMECHANGED = 0x0020;

        public const uint WM_GETICON = 0x007F;
        public const int ICON_SMALL = 0;
        public const int ICON_BIG = 1;
        public const int ICON_SMALL2 = 2;
        public const int GCLP_HICONSM = -34;
        public const int GCLP_HICON = -14;
        public const uint SMTO_ABORTIFHUNG = 0x0002;

        public const int WH_MOUSE_LL = 14;
        public const int VK_MENU = 0x12;
        public const int VK_SHIFT = 0x10;
        public const int VK_SPACE = 0x20;
        public const int WM_MOUSEMOVE = 0x0200;
        public const int WM_RBUTTONDOWN = 0x0204;
        public const int WM_RBUTTONUP = 0x0205;
        public const int WM_MBUTTONDOWN = 0x0207;
        public const int WM_MBUTTONUP = 0x0208;

        public static readonly IntPtr DPI_AWARENESS_CONTEXT_PER_MONITOR_AWARE_V2 = new IntPtr(-4);

        [StructLayout(LayoutKind.Sequential)]
        public struct POINT
        {
            public int X;
            public int Y;
        }

        [StructLayout(LayoutKind.Sequential)]
        public struct MSLLHOOKSTRUCT
        {
            public POINT pt;
            public uint mouseData;
            public uint flags;
            public uint time;
            public IntPtr dwExtraInfo;
        }

        public delegate IntPtr LowLevelMouseProc(int nCode, IntPtr wParam, IntPtr lParam);

        [StructLayout(LayoutKind.Sequential)]
        public struct RECT
        {
            public int Left;
            public int Top;
            public int Right;
            public int Bottom;

            public Rectangle ToRectangle()
            {
                return Rectangle.FromLTRB(Left, Top, Right, Bottom);
            }
        }

        public delegate bool EnumWindowsProc(IntPtr hWnd, IntPtr lParam);

        [DllImport("user32.dll", SetLastError = true)]
        public static extern bool RegisterHotKey(IntPtr hWnd, int id, int fsModifiers, int vk);

        [DllImport("user32.dll", SetLastError = true)]
        public static extern bool UnregisterHotKey(IntPtr hWnd, int id);

        [DllImport("user32.dll")]
        public static extern bool EnumWindows(EnumWindowsProc lpEnumFunc, IntPtr lParam);

        [DllImport("user32.dll")]
        public static extern IntPtr GetForegroundWindow();

        [DllImport("user32.dll")]
        public static extern bool SetForegroundWindow(IntPtr hWnd);

        [DllImport("user32.dll", SetLastError = true)]
        public static extern bool GetWindowRect(IntPtr hWnd, out RECT lpRect);

        [DllImport("user32.dll", SetLastError = true)]
        public static extern bool SetWindowPos(IntPtr hWnd, IntPtr hWndInsertAfter, int X, int Y, int cx, int cy, uint uFlags);

        [DllImport("user32.dll")]
        public static extern bool ShowWindow(IntPtr hWnd, int nCmdShow);

        [DllImport("user32.dll")]
        public static extern bool IsWindow(IntPtr hWnd);

        [DllImport("user32.dll")]
        public static extern bool IsWindowVisible(IntPtr hWnd);

        [DllImport("user32.dll")]
        public static extern bool IsIconic(IntPtr hWnd);

        [DllImport("user32.dll")]
        public static extern bool IsZoomed(IntPtr hWnd);

        [DllImport("user32.dll", SetLastError = true)]
        public static extern int GetWindowLong(IntPtr hWnd, int nIndex);

        [DllImport("user32.dll", CharSet = CharSet.Unicode)]
        public static extern int GetWindowText(IntPtr hWnd, StringBuilder lpString, int nMaxCount);

        [DllImport("user32.dll", CharSet = CharSet.Unicode)]
        public static extern int GetWindowTextLength(IntPtr hWnd);

        [DllImport("user32.dll", CharSet = CharSet.Unicode)]
        public static extern int GetClassName(IntPtr hWnd, StringBuilder lpClassName, int nMaxCount);

        [DllImport("user32.dll")]
        public static extern uint GetWindowThreadProcessId(IntPtr hWnd, out uint lpdwProcessId);

        [DllImport("user32.dll", SetLastError = true, CharSet = CharSet.Auto)]
        public static extern IntPtr SendMessageTimeout(
            IntPtr hWnd, uint Msg, IntPtr wParam, IntPtr lParam,
            uint fuFlags, uint uTimeout, out IntPtr lpdwResult);

        [DllImport("user32.dll", EntryPoint = "GetClassLongPtr")]
        private static extern IntPtr GetClassLongPtr64(IntPtr hWnd, int nIndex);

        [DllImport("user32.dll", EntryPoint = "GetClassLong")]
        private static extern uint GetClassLong32(IntPtr hWnd, int nIndex);

        [DllImport("user32.dll")]
        public static extern bool DestroyIcon(IntPtr hIcon);

        [DllImport("user32.dll")]
        public static extern IntPtr GetShellWindow();

        [DllImport("user32.dll")]
        public static extern IntPtr GetDesktopWindow();

        [DllImport("user32.dll")]
        public static extern IntPtr GetAncestor(IntPtr hwnd, uint gaFlags);

        [DllImport("user32.dll")]
        public static extern IntPtr GetLastActivePopup(IntPtr hWnd);

        [DllImport("user32.dll")]
        public static extern bool SetProcessDpiAwarenessContext(IntPtr value);

        [DllImport("user32.dll")]
        public static extern bool SetProcessDPIAware();

        [DllImport("dwmapi.dll")]
        public static extern int DwmGetWindowAttribute(IntPtr hwnd, int dwAttribute, out RECT pvAttribute, int cbAttribute);

        [DllImport("dwmapi.dll")]
        public static extern int DwmGetWindowAttribute(IntPtr hwnd, int dwAttribute, out int pvAttribute, int cbAttribute);

        [DllImport("user32.dll", CharSet = CharSet.Auto, SetLastError = true)]
        public static extern IntPtr SetWindowsHookEx(int idHook, LowLevelMouseProc lpfn, IntPtr hMod, uint dwThreadId);

        [DllImport("user32.dll", CharSet = CharSet.Auto, SetLastError = true)]
        [return: MarshalAs(UnmanagedType.Bool)]
        public static extern bool UnhookWindowsHookEx(IntPtr hhk);

        [DllImport("user32.dll", CharSet = CharSet.Auto, SetLastError = true)]
        public static extern IntPtr CallNextHookEx(IntPtr hhk, int nCode, IntPtr wParam, IntPtr lParam);

        [DllImport("kernel32.dll", CharSet = CharSet.Auto, SetLastError = true)]
        public static extern IntPtr GetModuleHandle(string lpModuleName);

        [DllImport("user32.dll")]
        public static extern short GetAsyncKeyState(int vKey);

        public static bool IsAltPressed()
        {
            return (GetAsyncKeyState(VK_MENU) & 0x8000) != 0;
        }

        public static bool IsShiftPressed()
        {
            return (GetAsyncKeyState(VK_SHIFT) & 0x8000) != 0;
        }

        public static void EnableDpiAwareness()
        {
            try
            {
                if (!SetProcessDpiAwarenessContext(DPI_AWARENESS_CONTEXT_PER_MONITOR_AWARE_V2))
                {
                    SetProcessDPIAware();
                }
            }
            catch
            {
                try
                {
                    SetProcessDPIAware();
                }
                catch
                {
                }
            }
        }

        public static IntPtr GetClassLongPtrSafe(IntPtr hWnd, int nIndex)
        {
            if (IntPtr.Size == 8)
            {
                return GetClassLongPtr64(hWnd, nIndex);
            }
            return new IntPtr(GetClassLong32(hWnd, nIndex));
        }

        public static string GetWindowTitle(IntPtr hWnd)
        {
            int len = GetWindowTextLength(hWnd);
            if (len <= 0)
            {
                return string.Empty;
            }
            StringBuilder sb = new StringBuilder(len + 1);
            GetWindowText(hWnd, sb, sb.Capacity);
            return sb.ToString();
        }

        public static string GetWindowClassName(IntPtr hWnd)
        {
            StringBuilder sb = new StringBuilder(256);
            GetClassName(hWnd, sb, sb.Capacity);
            return sb.ToString();
        }

        public static string GetProcessNameSafe(IntPtr hWnd)
        {
            uint pid;
            GetWindowThreadProcessId(hWnd, out pid);
            if (pid == 0)
            {
                return string.Empty;
            }
            try
            {
                using (Process p = Process.GetProcessById((int)pid))
                {
                    return p.ProcessName;
                }
            }
            catch
            {
                return string.Empty;
            }
        }

        public static string GetProcessPathSafe(IntPtr hWnd)
        {
            uint pid;
            GetWindowThreadProcessId(hWnd, out pid);
            if (pid == 0)
            {
                return string.Empty;
            }
            try
            {
                using (Process p = Process.GetProcessById((int)pid))
                {
                    return p.MainModule.FileName;
                }
            }
            catch
            {
                return string.Empty;
            }
        }

        public static bool IsCloaked(IntPtr hWnd)
        {
            int cloaked = 0;
            int hr = DwmGetWindowAttribute(hWnd, DWMWA_CLOAKED, out cloaked, sizeof(int));
            return hr == 0 && cloaked != 0;
        }

        public static Rectangle GetVisualBounds(IntPtr hWnd)
        {
            RECT dwmRect;
            int hr = DwmGetWindowAttribute(hWnd, DWMWA_EXTENDED_FRAME_BOUNDS, out dwmRect, Marshal.SizeOf(typeof(RECT)));
            if (hr == 0)
            {
                return dwmRect.ToRectangle();
            }
            RECT rawRect;
            if (GetWindowRect(hWnd, out rawRect))
            {
                return rawRect.ToRectangle();
            }
            return Rectangle.Empty;
        }

        public static Rectangle GetRawBounds(IntPtr hWnd)
        {
            RECT rawRect;
            if (GetWindowRect(hWnd, out rawRect))
            {
                return rawRect.ToRectangle();
            }
            return Rectangle.Empty;
        }

        public static bool IsTopMost(IntPtr hWnd)
        {
            int exStyle = GetWindowLong(hWnd, GWL_EXSTYLE);
            return (exStyle & (int)WS_EX_TOPMOST) != 0;
        }

        public static bool ToggleTopMost(IntPtr hWnd)
        {
            if (hWnd == IntPtr.Zero || !IsWindow(hWnd))
            {
                return false;
            }
            bool currentlyTop = IsTopMost(hWnd);
            IntPtr insertAfter = currentlyTop ? HWND_NOTOPMOST : HWND_TOPMOST;
            SetWindowPos(hWnd, insertAfter, 0, 0, 0, 0, SWP_NOMOVE | SWP_NOSIZE | SWP_NOACTIVATE);
            return !currentlyTop;
        }

        public static Icon TryGetWindowIcon(IntPtr hWnd)
        {
            IntPtr iconHandle = IntPtr.Zero;
            IntPtr result;
            if (SendMessageTimeout(hWnd, WM_GETICON, new IntPtr(ICON_SMALL2), IntPtr.Zero, SMTO_ABORTIFHUNG, 50, out result) != IntPtr.Zero && result != IntPtr.Zero)
            {
                iconHandle = result;
            }
            if (iconHandle == IntPtr.Zero && SendMessageTimeout(hWnd, WM_GETICON, new IntPtr(ICON_SMALL), IntPtr.Zero, SMTO_ABORTIFHUNG, 50, out result) != IntPtr.Zero && result != IntPtr.Zero)
            {
                iconHandle = result;
            }
            if (iconHandle == IntPtr.Zero)
            {
                iconHandle = GetClassLongPtrSafe(hWnd, GCLP_HICONSM);
            }
            if (iconHandle == IntPtr.Zero && SendMessageTimeout(hWnd, WM_GETICON, new IntPtr(ICON_BIG), IntPtr.Zero, SMTO_ABORTIFHUNG, 50, out result) != IntPtr.Zero && result != IntPtr.Zero)
            {
                iconHandle = result;
            }
            if (iconHandle == IntPtr.Zero)
            {
                iconHandle = GetClassLongPtrSafe(hWnd, GCLP_HICON);
            }
            if (iconHandle != IntPtr.Zero)
            {
                try
                {
                    using (Icon temp = Icon.FromHandle(iconHandle))
                    {
                        return (Icon)temp.Clone();
                    }
                }
                catch
                {
                }
            }
            string exePath = GetProcessPathSafe(hWnd);
            if (!string.IsNullOrEmpty(exePath))
            {
                try
                {
                    return Icon.ExtractAssociatedIcon(exePath);
                }
                catch
                {
                }
            }
            return null;
        }

        public static bool IsIgnoredClass(string className)
        {
            if (string.IsNullOrEmpty(className))
            {
                return true;
            }
            switch (className)
            {
                case "Progman":
                case "WorkerW":
                case "Shell_TrayWnd":
                case "Shell_SecondaryTrayWnd":
                case "Windows.UI.Core.CoreWindow":
                case "NotifyIconOverflowWindow":
                case "TopLevelWindowForOverflowXamlIsland":
                case "MultitaskingViewFrame":
                case "ForegroundStaging":
                case "TaskListThumbnailWnd":
                    return true;
                default:
                    return false;
            }
        }

        public static bool IsUserWindow(IntPtr hWnd, IntPtr excludeHandle, int ownPid)
        {
            if (hWnd == IntPtr.Zero || hWnd == excludeHandle)
            {
                return false;
            }
            if (hWnd == GetShellWindow() || hWnd == GetDesktopWindow())
            {
                return false;
            }
            if (!IsWindowVisible(hWnd) || IsIconic(hWnd))
            {
                return false;
            }

            uint pid;
            GetWindowThreadProcessId(hWnd, out pid);
            if ((int)pid == ownPid)
            {
                return false;
            }

            int style = GetWindowLong(hWnd, GWL_STYLE);
            if (((uint)style & WS_CHILD) != 0)
            {
                return false;
            }

            int exStyle = GetWindowLong(hWnd, GWL_EXSTYLE);
            if (((uint)exStyle & WS_EX_TOOLWINDOW) != 0 && ((uint)exStyle & WS_EX_APPWINDOW) == 0)
            {
                return false;
            }
            if (((uint)exStyle & WS_EX_NOACTIVATE) != 0 && ((uint)exStyle & WS_EX_APPWINDOW) == 0)
            {
                return false;
            }

            string className = GetWindowClassName(hWnd);
            if (IsIgnoredClass(className))
            {
                return false;
            }

            if (IsCloaked(hWnd))
            {
                return false;
            }

            string title = GetWindowTitle(hWnd);
            if (string.IsNullOrWhiteSpace(title))
            {
                return false;
            }

            Rectangle rect = GetVisualBounds(hWnd);
            if (rect.Width < 120 || rect.Height < 80)
            {
                return false;
            }

            return true;
        }

        public static List<WindowInfo> GetVisibleUserWindows(IntPtr excludeHandle, bool loadIcons)
        {
            List<WindowInfo> result = new List<WindowInfo>();
            int ownPid = Process.GetCurrentProcess().Id;

            EnumWindows(delegate(IntPtr hWnd, IntPtr lParam)
            {
                if (!IsUserWindow(hWnd, excludeHandle, ownPid))
                {
                    return true;
                }

                Rectangle rawBounds = GetRawBounds(hWnd);
                Rectangle visualBounds = GetVisualBounds(hWnd);
                WindowInfo info = new WindowInfo();
                info.Handle = hWnd;
                info.Title = GetWindowTitle(hWnd);
                info.ProcessName = GetProcessNameSafe(hWnd);
                info.Bounds = rawBounds;
                info.VisualBounds = visualBounds;
                info.IsMaximized = IsZoomed(hWnd);
                info.IsTopMost = IsTopMost(hWnd);
                if (loadIcons && result.Count < 8)
                {
                    info.SmallIcon = TryGetWindowIcon(hWnd);
                }
                result.Add(info);
                return true;
            }, IntPtr.Zero);

            return result;
        }

        public static void DisposeWindowIcons(List<WindowInfo> windows)
        {
            if (windows == null)
            {
                return;
            }
            for (int i = 0; i < windows.Count; i++)
            {
                if (windows[i].SmallIcon != null)
                {
                    windows[i].SmallIcon.Dispose();
                    windows[i].SmallIcon = null;
                }
            }
        }

        public static bool MoveWindowVisual(IntPtr hWnd, Rectangle targetVisualRect)
        {
            if (hWnd == IntPtr.Zero || !IsWindow(hWnd))
            {
                return false;
            }
            try
            {
                if (IsZoomed(hWnd) || IsIconic(hWnd))
                {
                    ShowWindow(hWnd, SW_RESTORE);
                }

                Rectangle rawBefore = GetRawBounds(hWnd);
                Rectangle visBefore = GetVisualBounds(hWnd);

                int padLeft = visBefore.Left - rawBefore.Left;
                int padTop = visBefore.Top - rawBefore.Top;
                int padRight = rawBefore.Right - visBefore.Right;
                int padBottom = rawBefore.Bottom - visBefore.Bottom;

                int x = targetVisualRect.Left - padLeft;
                int y = targetVisualRect.Top - padTop;
                int w = targetVisualRect.Width + padLeft + padRight;
                int h = targetVisualRect.Height + padTop + padBottom;

                bool ok = SetWindowPos(hWnd, IntPtr.Zero, x, y, w, h, SWP_NOZORDER | SWP_NOACTIVATE | SWP_SHOWWINDOW);
                if (!ok)
                {
                    return false;
                }

                // Second pass compensates when DPI/style changes border metrics after restore.
                Rectangle rawAfter = GetRawBounds(hWnd);
                Rectangle visAfter = GetVisualBounds(hWnd);
                int adjLeft = visAfter.Left - rawAfter.Left;
                int adjTop = visAfter.Top - rawAfter.Top;
                int adjRight = rawAfter.Right - visAfter.Right;
                int adjBottom = rawAfter.Bottom - visAfter.Bottom;

                if (adjLeft != padLeft || adjTop != padTop || adjRight != padRight || adjBottom != padBottom)
                {
                    int x2 = targetVisualRect.Left - adjLeft;
                    int y2 = targetVisualRect.Top - adjTop;
                    int w2 = targetVisualRect.Width + adjLeft + adjRight;
                    int h2 = targetVisualRect.Height + adjTop + adjBottom;
                    SetWindowPos(hWnd, IntPtr.Zero, x2, y2, w2, h2, SWP_NOZORDER | SWP_NOACTIVATE | SWP_SHOWWINDOW);
                }
                return true;
            }
            catch
            {
                return false;
            }
        }

        public static bool RestoreWindowRaw(IntPtr hWnd, Rectangle rawRect, bool wasMaximized)
        {
            if (hWnd == IntPtr.Zero || !IsWindow(hWnd))
            {
                return false;
            }
            try
            {
                if (wasMaximized)
                {
                    SetWindowPos(hWnd, IntPtr.Zero, rawRect.Left, rawRect.Top, rawRect.Width, rawRect.Height, SWP_NOZORDER | SWP_NOACTIVATE);
                    ShowWindow(hWnd, SW_MAXIMIZE);
                }
                else
                {
                    if (IsZoomed(hWnd) || IsIconic(hWnd))
                    {
                        ShowWindow(hWnd, SW_RESTORE);
                    }
                    SetWindowPos(hWnd, IntPtr.Zero, rawRect.Left, rawRect.Top, rawRect.Width, rawRect.Height, SWP_NOZORDER | SWP_NOACTIVATE | SWP_SHOWWINDOW);
                }
                return true;
            }
            catch
            {
                return false;
            }
        }

        public static bool IsFullscreenAppActive(Screen screen, IntPtr ownOverlayHandle)
        {
            if (screen == null)
            {
                return false;
            }
            IntPtr fg = GetForegroundWindow();
            if (fg == IntPtr.Zero || fg == ownOverlayHandle)
            {
                return false;
            }
            if (fg == GetShellWindow() || fg == GetDesktopWindow())
            {
                return false;
            }
            string className = GetWindowClassName(fg);
            if (IsIgnoredClass(className))
            {
                return false;
            }
            if (IsZoomed(fg))
            {
                // Normal maximized windows fit WorkingArea, not full Bounds with taskbar.
                Rectangle raw = GetRawBounds(fg);
                Rectangle vis = GetVisualBounds(fg);
                return vis.Width >= screen.Bounds.Width && vis.Height >= screen.Bounds.Height;
            }
            Rectangle bounds = GetRawBounds(fg);
            return bounds.Left <= screen.Bounds.Left
                && bounds.Top <= screen.Bounds.Top
                && bounds.Right >= screen.Bounds.Right
                && bounds.Bottom >= screen.Bounds.Bottom;
        }

        public static bool IsRunningAsAdmin()
        {
            try
            {
                using (WindowsIdentity id = WindowsIdentity.GetCurrent())
                {
                    WindowsPrincipal principal = new WindowsPrincipal(id);
                    return principal.IsInRole(WindowsBuiltInRole.Administrator);
                }
            }
            catch
            {
                return false;
            }
        }

        public static bool RestartAsAdmin()
        {
            try
            {
                ProcessStartInfo psi = new ProcessStartInfo();
                psi.FileName = Application.ExecutablePath;
                psi.UseShellExecute = true;
                psi.Verb = "runas";
                Process.Start(psi);
                return true;
            }
            catch
            {
                return false;
            }
        }
    }
}
