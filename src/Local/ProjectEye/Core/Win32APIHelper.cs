using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.Runtime.InteropServices;
using System.Text;
using System.Windows;
using System.Windows.Interop;

namespace ProjectEye.Core
{
    public class Win32APIHelper
    {
        private const int GWL_STYLE = -16;
        private const uint WS_CAPTION = 0x00C00000;
        private const uint WS_THICKFRAME = 0x00040000;
        private const uint MONITOR_DEFAULTTONEAREST = 0x00000002;
        private static readonly IntPtr HWND_TOPMOST = new IntPtr(-1);
        private const uint SWP_NOACTIVATE = 0x0010;
        private const uint SWP_NOOWNERZORDER = 0x0200;
        private const uint SWP_SHOWWINDOW = 0x0040;

        /// <summary>
        /// 桌面/任务栏等系统壳层窗口类名，避免将桌面误判为全屏应用
        /// </summary>
        private static readonly HashSet<string> ShellWindowClasses = new HashSet<string>(StringComparer.OrdinalIgnoreCase)
        {
            "Progman",
            "WorkerW",
            "Shell_TrayWnd",
            "Shell_SecondaryTrayWnd",
            "DesktopBackgroundClass",
            "ImmersiveLauncher",
            "MultitaskingViewFrame"
        };

        /// <summary>
        /// 获取鼠标坐标
        /// </summary>
        /// <param name="lpPoint"></param>
        /// <returns></returns>
        [DllImport("user32.dll", SetLastError = true)]
        [return: MarshalAs(UnmanagedType.Bool)]
        public static extern bool GetCursorPos(out Point lpPoint);

        [StructLayout(LayoutKind.Sequential)]
        private struct LASTINPUTINFO
        {
            public uint cbSize;
            public uint dwTime;
        }

        [DllImport("user32.dll")]
        [return: MarshalAs(UnmanagedType.Bool)]
        private static extern bool GetLastInputInfo(ref LASTINPUTINFO plii);

        /// <summary>
        /// 获取距离上次键盘或鼠标操作的空闲时长
        /// </summary>
        /// <returns></returns>
        public static TimeSpan GetIdleTimeSpan()
        {
            var lastInputInfo = new LASTINPUTINFO
            {
                cbSize = (uint)Marshal.SizeOf(typeof(LASTINPUTINFO))
            };
            if (!GetLastInputInfo(ref lastInputInfo))
            {
                return TimeSpan.Zero;
            }
            uint idleMilliseconds = unchecked((uint)Environment.TickCount - lastInputInfo.dwTime);
            return TimeSpan.FromMilliseconds(idleMilliseconds);
        }

        #region 窗口类
        /// <summary>
        /// 获取窗口标题
        /// </summary>
        /// <param name="hWnd"></param>
        /// <param name="lpString"></param>
        /// <param name="nMaxCount"></param>
        /// <returns></returns>
        [DllImport("user32", SetLastError = true)]
        public static extern int GetWindowText(IntPtr hWnd, StringBuilder lpString, int nMaxCount);
        /// <summary>
        /// 获取窗口类名
        /// </summary>
        /// <param name="hWnd"></param>
        /// <param name="lpString"></param>
        /// <param name="nMaxCount"></param>
        /// <returns></returns>
        [DllImport("user32.dll")]
        public static extern int GetClassName(IntPtr hWnd, StringBuilder lpString, int nMaxCount);
        /// <summary>
        /// 获取当前焦点窗口句柄
        /// </summary>
        /// <returns></returns>
        [DllImport("user32.dll", CharSet = CharSet.Auto, ExactSpelling = true)]
        public static extern IntPtr GetForegroundWindow();
        /// <summary>
        /// 窗口是否最大化
        /// </summary>
        /// <param name="hWnd"></param>
        /// <returns></returns>
        [DllImport("user32.dll")]
        public static extern bool IsZoomed(IntPtr hWnd);
        /// <summary>
        /// 获取窗口位置
        /// </summary>
        /// <param name="hWnd"></param>
        /// <param name="lpRect"></param>
        /// <returns></returns>
        [DllImport("user32.dll")]
        [return: MarshalAs(UnmanagedType.Bool)]
        public static extern bool GetWindowRect(IntPtr hWnd, ref RECT lpRect);

        [DllImport("user32.dll")]
        private static extern IntPtr GetDesktopWindow();

        [DllImport("user32.dll")]
        private static extern IntPtr GetShellWindow();

        [DllImport("user32.dll")]
        [return: MarshalAs(UnmanagedType.Bool)]
        private static extern bool IsWindowVisible(IntPtr hWnd);

        [DllImport("user32.dll")]
        [return: MarshalAs(UnmanagedType.Bool)]
        private static extern bool IsIconic(IntPtr hWnd);

        [DllImport("user32.dll", SetLastError = true)]
        private static extern uint GetWindowThreadProcessId(IntPtr hWnd, out uint lpdwProcessId);

        [DllImport("user32.dll", SetLastError = true)]
        private static extern int GetWindowLong(IntPtr hWnd, int nIndex);

        [DllImport("user32.dll")]
        private static extern IntPtr MonitorFromWindow(IntPtr hwnd, uint dwFlags);

        [DllImport("user32.dll")]
        [return: MarshalAs(UnmanagedType.Bool)]
        private static extern bool GetMonitorInfo(IntPtr hMonitor, ref MONITORINFO lpmi);

        private delegate bool MonitorEnumProc(IntPtr hMonitor, IntPtr hdcMonitor, ref RECT lprcMonitor, IntPtr dwData);

        [DllImport("user32.dll")]
        [return: MarshalAs(UnmanagedType.Bool)]
        private static extern bool EnumDisplayMonitors(IntPtr hdc, IntPtr lprcClip, MonitorEnumProc lpfnEnum, IntPtr dwData);

        [DllImport("user32.dll", CharSet = CharSet.Auto)]
        [return: MarshalAs(UnmanagedType.Bool)]
        private static extern bool GetMonitorInfo(IntPtr hMonitor, ref MONITORINFOEX lpmi);

        [DllImport("user32.dll", SetLastError = true)]
        [return: MarshalAs(UnmanagedType.Bool)]
        private static extern bool SetWindowPos(IntPtr hWnd, IntPtr hWndInsertAfter, int X, int Y, int cx, int cy, uint uFlags);

        [DllImport("shell32.dll")]
        private static extern int SHQueryUserNotificationState(out QUERY_USER_NOTIFICATION_STATE pquns);

        private enum QUERY_USER_NOTIFICATION_STATE
        {
            QUNS_NOT_PRESENT = 1,
            QUNS_BUSY = 2,
            QUNS_RUNNING_D3D_FULL_SCREEN = 3,
            QUNS_PRESENTATION_MODE = 4,
            QUNS_ACCEPTS_NOTIFICATIONS = 5,
            QUNS_QUIET_TIME = 6,
            QUNS_APP = 7
        }

        [StructLayout(LayoutKind.Sequential)]
        public struct RECT
        {
            public int Left;                             //最左坐标
            public int Top;                             //最上坐标
            public int Right;                           //最右坐标
            public int Bottom;                        //最下坐标
        }

        [StructLayout(LayoutKind.Sequential)]
        private struct MONITORINFO
        {
            public int cbSize;
            public RECT rcMonitor;
            public RECT rcWork;
            public uint dwFlags;
        }

        [StructLayout(LayoutKind.Sequential, CharSet = CharSet.Auto)]
        private struct MONITORINFOEX
        {
            public int cbSize;
            public RECT rcMonitor;
            public RECT rcWork;
            public uint dwFlags;
            [MarshalAs(UnmanagedType.ByValTStr, SizeConst = 32)]
            public string szDevice;
        }

        /// <summary>
        /// 获取指定显示设备在当前进程 Win32 坐标系下的完整区域
        /// </summary>
        public static bool TryGetMonitorRect(string deviceName, out RECT monitorRect)
        {
            RECT foundRect = new RECT();
            bool found = false;

            if (!string.IsNullOrEmpty(deviceName))
            {
                EnumDisplayMonitors(IntPtr.Zero, IntPtr.Zero, delegate (IntPtr hMonitor, IntPtr hdcMonitor, ref RECT lprcMonitor, IntPtr dwData)
                {
                    var mi = new MONITORINFOEX();
                    mi.cbSize = Marshal.SizeOf(typeof(MONITORINFOEX));
                    if (GetMonitorInfo(hMonitor, ref mi) &&
                        string.Equals(mi.szDevice, deviceName, StringComparison.OrdinalIgnoreCase))
                    {
                        foundRect = mi.rcMonitor;
                        found = true;
                        return false;
                    }
                    return true;
                }, IntPtr.Zero);
            }

            monitorRect = foundRect;
            return found;
        }

        /// <summary>
        /// 使用 Win32 SetWindowPos 将全屏窗口精确贴齐指定显示器（同坐标系，避免多屏混杂 DPI 偏移或放大错位）
        /// </summary>
        public static void SetWindowBoundsToMonitor(Window window, string deviceName)
        {
            if (window == null || string.IsNullOrEmpty(deviceName))
            {
                return;
            }

            IntPtr hWnd = new WindowInteropHelper(window).Handle;
            if (hWnd == IntPtr.Zero)
            {
                return;
            }

            if (TryGetMonitorRect(deviceName, out RECT rc))
            {
                int width = rc.Right - rc.Left;
                int height = rc.Bottom - rc.Top;
                if (width > 0 && height > 0)
                {
                    uint flags = SWP_NOACTIVATE | SWP_NOOWNERZORDER;
                    if (window.IsVisible)
                    {
                        flags |= SWP_SHOWWINDOW;
                    }
                    SetWindowPos(hWnd, HWND_TOPMOST, rc.Left, rc.Top, width, height, flags);
                }
            }
        }

        /// <summary>
        /// 窗口信息结构
        /// </summary>
        public struct WindowInfo
        {
            /// <summary>
            /// 窗口宽度
            /// </summary>
            public int Width;
            /// <summary>
            /// 窗口高度
            /// </summary>
            public int Height;
            /// <summary>
            /// 窗口标题
            /// </summary>
            public string Title;
            /// <summary>
            /// 窗口类名
            /// </summary>
            public string ClassName;
            /// <summary>
            /// 是否全屏
            /// </summary>
            public bool IsFullScreen;
            /// <summary>
            /// 是否最大化
            /// </summary>
            public bool IsZoomed;
        }

        /// <summary>
        /// 获取 Windows Shell 用户通知状态
        /// </summary>
        private static QUERY_USER_NOTIFICATION_STATE GetUserNotificationState()
        {
            try
            {
                if (SHQueryUserNotificationState(out QUERY_USER_NOTIFICATION_STATE state) == 0)
                {
                    return state;
                }
            }
            catch
            {
            }
            return QUERY_USER_NOTIFICATION_STATE.QUNS_ACCEPTS_NOTIFICATIONS;
        }

        /// <summary>
        /// 判断指定前景窗口是否覆盖其所在显示器的完整区域（同坐标系，兼容高 DPI 与多显示器）
        /// </summary>
        private static bool IsWindowFullScreen(
            IntPtr hWnd,
            string className,
            bool isZoomed,
            RECT windowRect,
            QUERY_USER_NOTIFICATION_STATE notificationState)
        {
            if (hWnd == IntPtr.Zero || hWnd == GetDesktopWindow() || hWnd == GetShellWindow())
            {
                return false;
            }

            if (!IsWindowVisible(hWnd) || IsIconic(hWnd))
            {
                return false;
            }

            if (!string.IsNullOrEmpty(className) && ShellWindowClasses.Contains(className))
            {
                return false;
            }

            // 排除本程序自身窗口
            GetWindowThreadProcessId(hWnd, out uint pid);
            if (pid == (uint)Process.GetCurrentProcess().Id)
            {
                return false;
            }

            // 获取前景窗口当前所在的显示器信息（与 GetWindowRect 使用同一坐标系）
            IntPtr hMonitor = MonitorFromWindow(hWnd, MONITOR_DEFAULTTONEAREST);
            if (hMonitor == IntPtr.Zero)
            {
                return false;
            }

            MONITORINFO monitorInfo = new MONITORINFO();
            monitorInfo.cbSize = Marshal.SizeOf(typeof(MONITORINFO));
            if (!GetMonitorInfo(hMonitor, ref monitorInfo))
            {
                return false;
            }

            RECT monitorRect = monitorInfo.rcMonitor;
            bool coversMonitor = windowRect.Left <= monitorRect.Left
                && windowRect.Top <= monitorRect.Top
                && windowRect.Right >= monitorRect.Right
                && windowRect.Bottom >= monitorRect.Bottom;

            if (!coversMonitor)
            {
                return false;
            }

            // 排除“任务栏自动隐藏/无任务栏副屏上的普通最大化窗口”：
            // 保留标准标题栏和可调边框的最大化窗口不是全屏（除非系统明确标记 QUNS_BUSY，例如部分全屏 UWP 应用）
            uint style = unchecked((uint)GetWindowLong(hWnd, GWL_STYLE));
            bool hasCaption = (style & WS_CAPTION) == WS_CAPTION;
            bool hasThickFrame = (style & WS_THICKFRAME) == WS_THICKFRAME;
            if (isZoomed && hasCaption && hasThickFrame && notificationState != QUERY_USER_NOTIFICATION_STATE.QUNS_BUSY)
            {
                return false;
            }

            return true;
        }

        /// <summary>
        /// 获取当前焦点窗口信息
        /// </summary>
        /// <returns></returns>
        public static WindowInfo GetFocusWindowInfo()
        {
            var result = new WindowInfo
            {
                Title = string.Empty,
                ClassName = string.Empty,
                IsFullScreen = false
            };

            // 1. 先检查系统级独占全屏 / 演示模式状态（DirectX 独占全屏游戏、Windows 演示设置等）
            QUERY_USER_NOTIFICATION_STATE notificationState = GetUserNotificationState();
            bool isExclusiveFullScreen = notificationState == QUERY_USER_NOTIFICATION_STATE.QUNS_RUNNING_D3D_FULL_SCREEN
                || notificationState == QUERY_USER_NOTIFICATION_STATE.QUNS_PRESENTATION_MODE;

            // 2. 获取当前焦点窗口信息
            IntPtr hWnd = GetForegroundWindow();
            if (hWnd == IntPtr.Zero)
            {
                result.IsFullScreen = isExclusiveFullScreen;
                return result;
            }

            RECT rect = new RECT();
            bool hasRect = GetWindowRect(hWnd, ref rect);
            result.IsZoomed = IsZoomed(hWnd);
            if (hasRect)
            {
                result.Width = rect.Right - rect.Left;
                result.Height = rect.Bottom - rect.Top;
            }

            // 获取窗口标题
            StringBuilder title = new StringBuilder(256);
            GetWindowText(hWnd, title, title.Capacity);
            result.Title = title.ToString();

            // 获取窗口类名
            StringBuilder className = new StringBuilder(256);
            GetClassName(hWnd, className, className.Capacity);
            result.ClassName = className.ToString();

            // 3. 综合判断全屏：独占全屏/演示模式 或 前景窗口完整覆盖所在显示器
            result.IsFullScreen = isExclusiveFullScreen
                || (hasRect && IsWindowFullScreen(hWnd, result.ClassName, result.IsZoomed, rect, notificationState));

            return result;
        }
        #endregion

        #region 获取系统信息
        [DllImport("ntdll.dll", SetLastError = true)]
        internal static extern uint RtlGetVersion(out OsVersionInfo versionInformation); 

        [StructLayout(LayoutKind.Sequential)]
        internal struct OsVersionInfo
        {
            private readonly uint OsVersionInfoSize;

            internal readonly uint MajorVersion;
            internal readonly uint MinorVersion;

            private readonly uint BuildNumber;

            private readonly uint PlatformId;

            [MarshalAs(UnmanagedType.ByValTStr, SizeConst = 128)]
            private readonly string CSDVersion;
        }
        #endregion
    }
}
