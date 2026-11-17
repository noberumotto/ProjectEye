using ProjectEye.Core;
using System;
using System.Runtime.InteropServices;
using System.Windows;
using System.Windows.Interop;
using System.Windows.Threading;

namespace ProjectEye.Views
{
    /// <summary>
    /// LongRestWindow.xaml 的交互逻辑
    /// 长休息倒计时窗口，显示在所属屏幕右下角，鼠标穿透且不抢占焦点
    /// </summary>
    public partial class LongRestWindow : Window
    {
        private const int GWL_EXSTYLE = -20;
        private const int WS_EX_TRANSPARENT = 0x00000020;
        private const int WS_EX_TOOLWINDOW = 0x00000080;
        private const int WS_EX_NOACTIVATE = 0x08000000;
        private const int SW_SHOWNOACTIVATE = 4;
        private const int WM_MOUSEACTIVATE = 0x0021;
        private const int MA_NOACTIVATE = 3;
        private static readonly IntPtr HWND_TOPMOST = new IntPtr(-1);
        private const uint SWP_NOSIZE = 0x0001;
        private const uint SWP_NOMOVE = 0x0002;
        private const uint SWP_NOACTIVATE = 0x0010;
        private const uint SWP_SHOWWINDOW = 0x0040;
        private const uint SWP_FRAMECHANGED = 0x0020;
        private const uint RDW_INVALIDATE = 0x0001;
        private const uint RDW_INTERNALPAINT = 0x0002;
        private const uint RDW_ERASE = 0x0004;
        private const uint RDW_ALLCHILDREN = 0x0080;
        private const uint RDW_UPDATENOW = 0x0100;
        private const uint RDW_FRAME = 0x0400;

        [DllImport("user32.dll")]
        private static extern int GetWindowLong(IntPtr hwnd, int index);
        [DllImport("user32.dll")]
        private static extern int SetWindowLong(IntPtr hwnd, int index, int newStyle);
        [DllImport("user32.dll")]
        private static extern bool ShowWindow(IntPtr hwnd, int nCmdShow);
        [DllImport("user32.dll")]
        private static extern bool SetWindowPos(IntPtr hwnd, IntPtr hwndInsertAfter, int x, int y, int cx, int cy, uint flags);
        [DllImport("user32.dll")]
        private static extern bool RedrawWindow(IntPtr hwnd, IntPtr lprcUpdate, IntPtr hrgnUpdate, uint flags);

        private bool isWarmed;
        private bool isWarming;
        private bool isUserVisible;

        public LongRestWindow()
        {
            InitializeComponent();
            SourceInitialized += LongRestWindow_SourceInitialized;
            Loaded += LongRestWindow_Loaded;
        }

        private void LongRestWindow_SourceInitialized(object sender, EventArgs e)
        {
            var hwnd = new WindowInteropHelper(this).Handle;
            var source = HwndSource.FromHwnd(hwnd);
            if (source != null)
            {
                source.AddHook(WndProc);
            }
            if (!isWarming)
            {
                PlaceOnScreen();
            }
        }

        private void LongRestWindow_Loaded(object sender, RoutedEventArgs e)
        {
            if (!isWarming)
            {
                PlaceOnScreen();
            }
        }

        private IntPtr WndProc(IntPtr hwnd, int msg, IntPtr wParam, IntPtr lParam, ref bool handled)
        {
            if (msg == WM_MOUSEACTIVATE)
            {
                handled = true;
                return new IntPtr(MA_NOACTIVATE);
            }
            return IntPtr.Zero;
        }

        /// <summary>
        /// 在所属屏幕右下角创建 HWND 并保持 Visible。分层窗口首次 Show 时 DWM 往往不上屏，
        /// 之后用 Opacity 显隐，避免再走 Hidden→Visible 这条首次合成失败的路径。
        /// </summary>
        public void WarmUp()
        {
            if (isWarmed)
            {
                return;
            }
            isWarming = true;
            ShowActivated = false;
            PlaceOnScreen();
            Opacity = 0.01;
            Show();
            isWarming = false;
            PlaceOnScreen();
            ApplyClickThrough();
            RaiseZOrder();
            if (!isUserVisible)
            {
                Opacity = 0;
            }
            isWarmed = true;
        }

        /// <summary>
        /// 定位到所属屏幕工作区右下角
        /// </summary>
        public void PlaceOnScreen()
        {
            var deviceName = Tag as string;
            var screen = System.Windows.Forms.Screen.PrimaryScreen;
            if (!string.IsNullOrEmpty(deviceName))
            {
                foreach (var s in System.Windows.Forms.Screen.AllScreens)
                {
                    if (s.DeviceName == deviceName)
                    {
                        screen = s;
                        break;
                    }
                }
            }
            var size = WindowManager.GetSize(screen);
            var margin = WindowManager.ToDips(16, size.XDPI);
            Left = WindowManager.ToDips(screen.WorkingArea.Right, size.XDPI) - Width - margin;
            Top = WindowManager.ToDips(screen.WorkingArea.Bottom, size.YDPI) - Height - margin;
        }

        /// <summary>
        /// 显示给用户：只改 Opacity 和 z 序，不再 Hide/Show。
        /// </summary>
        public void EnsureShown()
        {
            isUserVisible = true;
            if (!isWarmed)
            {
                WarmUp();
            }
            if (!IsVisible)
            {
                Show();
            }
            PlaceOnScreen();
            Visibility = Visibility.Visible;
            Opacity = 1;
            UpdateLayout();
            InvalidateVisual();
            RaiseZOrder();
            ForceLayeredUpdate();
            ApplyClickThrough();
            Dispatcher.BeginInvoke(new Action(ForceLayeredUpdate), DispatcherPriority.Render);
        }

        /// <summary>
        /// 对用户隐藏：保持 HWND Visible，只把透明度降为 0。
        /// </summary>
        public void HideFromUser()
        {
            isUserVisible = false;
            Opacity = 0;
        }

        private void RaiseZOrder()
        {
            Topmost = false;
            Topmost = true;
            var hwnd = new WindowInteropHelper(this).Handle;
            if (hwnd == IntPtr.Zero)
            {
                return;
            }
            ShowWindow(hwnd, SW_SHOWNOACTIVATE);
            SetWindowPos(hwnd, HWND_TOPMOST, 0, 0, 0, 0,
                SWP_NOMOVE | SWP_NOSIZE | SWP_NOACTIVATE | SWP_SHOWWINDOW | SWP_FRAMECHANGED);
            RedrawWindow(hwnd, IntPtr.Zero, IntPtr.Zero,
                RDW_INVALIDATE | RDW_INTERNALPAINT | RDW_ERASE | RDW_UPDATENOW | RDW_ALLCHILDREN | RDW_FRAME);
        }

        private void ForceLayeredUpdate()
        {
            if (!isUserVisible)
            {
                return;
            }
            Opacity = 0.99;
            Opacity = 1;
            RaiseZOrder();
            ApplyClickThrough();
        }

        private void ApplyClickThrough()
        {
            var hwnd = new WindowInteropHelper(this).Handle;
            if (hwnd == IntPtr.Zero)
            {
                return;
            }
            int exStyle = GetWindowLong(hwnd, GWL_EXSTYLE);
            SetWindowLong(hwnd, GWL_EXSTYLE, exStyle | WS_EX_TRANSPARENT | WS_EX_TOOLWINDOW | WS_EX_NOACTIVATE);
        }
    }
}
