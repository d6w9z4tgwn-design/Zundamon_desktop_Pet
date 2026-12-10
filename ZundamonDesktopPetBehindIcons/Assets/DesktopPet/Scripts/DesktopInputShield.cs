using System;
using System.Runtime.InteropServices;
using UnityEngine;

namespace ZundamonDesktopPet
{
    /// <summary>
    /// Creates a fully transparent native child window above Explorer's desktop icon view.
    /// It is shown only over the pet while direct interaction is allowed.
    /// The actual pet logic still polls the global mouse state, so this window only prevents
    /// Explorer from starting icon selection / desktop drag operations underneath the pet.
    /// </summary>
    public sealed class DesktopInputShield : IDisposable
    {
#if UNITY_STANDALONE_WIN && !UNITY_EDITOR
        private const uint WsChild = 0x40000000;
        private const uint WsVisible = 0x10000000;

        private const uint WsExLayered = 0x00080000;
        private const uint WsExToolWindow = 0x00000080;
        private const uint WsExNoActivate = 0x08000000;

        private const uint LwaAlpha = 0x00000002;

        private const int SwHide = 0;
        private const int SwShowNoActivate = 4;

        private const uint SwpNoActivate = 0x0010;
        private const uint SwpShowWindow = 0x0040;

        private const uint WmMouseActivate = 0x0021;
        private const uint WmNcHitTest = 0x0084;
        private const uint WmEraseBkgnd = 0x0014;
        private const int MaNoActivate = 3;
        private const int HtClient = 1;

        private static readonly IntPtr HwndTop = IntPtr.Zero;

        [StructLayout(LayoutKind.Sequential, CharSet = CharSet.Unicode)]
        private struct WndClassEx
        {
            public uint cbSize;
            public uint style;
            public IntPtr lpfnWndProc;
            public int cbClsExtra;
            public int cbWndExtra;
            public IntPtr hInstance;
            public IntPtr hIcon;
            public IntPtr hCursor;
            public IntPtr hbrBackground;
            [MarshalAs(UnmanagedType.LPWStr)] public string lpszMenuName;
            [MarshalAs(UnmanagedType.LPWStr)] public string lpszClassName;
            public IntPtr hIconSm;
        }

        [StructLayout(LayoutKind.Sequential)]
        private struct Point
        {
            public int X;
            public int Y;
        }

        [UnmanagedFunctionPointer(CallingConvention.Winapi)]
        private delegate IntPtr WindowProc(IntPtr hWnd, uint msg, IntPtr wParam, IntPtr lParam);

        [DllImport("kernel32.dll", CharSet = CharSet.Unicode)]
        private static extern IntPtr GetModuleHandle(string moduleName);

        [DllImport("user32.dll", CharSet = CharSet.Unicode, SetLastError = true)]
        private static extern ushort RegisterClassEx(ref WndClassEx wndClass);

        [DllImport("user32.dll", CharSet = CharSet.Unicode, SetLastError = true)]
        private static extern bool UnregisterClass(string className, IntPtr instance);

        [DllImport("user32.dll", CharSet = CharSet.Unicode, SetLastError = true)]
        private static extern IntPtr CreateWindowEx(
            uint exStyle,
            string className,
            string windowName,
            uint style,
            int x,
            int y,
            int width,
            int height,
            IntPtr parent,
            IntPtr menu,
            IntPtr instance,
            IntPtr param);

        [DllImport("user32.dll")]
        private static extern bool DestroyWindow(IntPtr hWnd);

        [DllImport("user32.dll")]
        private static extern bool ShowWindow(IntPtr hWnd, int command);

        [DllImport("user32.dll")]
        private static extern bool SetWindowPos(
            IntPtr hWnd,
            IntPtr insertAfter,
            int x,
            int y,
            int width,
            int height,
            uint flags);

        [DllImport("user32.dll")]
        private static extern bool SetLayeredWindowAttributes(IntPtr hWnd, uint colorKey, byte alpha, uint flags);

        [DllImport("user32.dll")]
        private static extern bool ScreenToClient(IntPtr hWnd, ref Point point);

        [DllImport("user32.dll")]
        private static extern IntPtr DefWindowProc(IntPtr hWnd, uint msg, IntPtr wParam, IntPtr lParam);

        [DllImport("user32.dll")]
        private static extern bool IsWindow(IntPtr hWnd);

        private readonly string _className;
        private readonly IntPtr _instance;
        private readonly WindowProc _windowProc;
        private IntPtr _window;
        private IntPtr _parent;
        private bool _classRegistered;
        private bool _visible;
#endif

        public bool IsReady
        {
            get
            {
#if UNITY_STANDALONE_WIN && !UNITY_EDITOR
                return _window != IntPtr.Zero && IsWindow(_window);
#else
                return false;
#endif
            }
        }

        public DesktopInputShield()
        {
#if UNITY_STANDALONE_WIN && !UNITY_EDITOR
            _className = "ZundamonDesktopInputShield_" + System.Diagnostics.Process.GetCurrentProcess().Id;
            _instance = GetModuleHandle(null);
            _windowProc = WindowProcedure;
#endif
        }

        public bool Initialize(IntPtr desktopIconHost)
        {
            DisposeWindowOnly();

#if UNITY_STANDALONE_WIN && !UNITY_EDITOR
            if (desktopIconHost == IntPtr.Zero) return false;
            _parent = desktopIconHost;

            if (!_classRegistered)
            {
                var wndClass = new WndClassEx
                {
                    cbSize = (uint)Marshal.SizeOf<WndClassEx>(),
                    style = 0,
                    lpfnWndProc = Marshal.GetFunctionPointerForDelegate(_windowProc),
                    cbClsExtra = 0,
                    cbWndExtra = 0,
                    hInstance = _instance,
                    hIcon = IntPtr.Zero,
                    hCursor = IntPtr.Zero,
                    hbrBackground = IntPtr.Zero,
                    lpszMenuName = null,
                    lpszClassName = _className,
                    hIconSm = IntPtr.Zero
                };

                var atom = RegisterClassEx(ref wndClass);
                if (atom == 0) return false;
                _classRegistered = true;
            }

            _window = CreateWindowEx(
                WsExLayered | WsExToolWindow | WsExNoActivate,
                _className,
                string.Empty,
                WsChild | WsVisible,
                0,
                0,
                1,
                1,
                _parent,
                IntPtr.Zero,
                _instance,
                IntPtr.Zero);

            if (_window == IntPtr.Zero) return false;

            // Alpha 0 is hit-test transparent for layered windows. Use 1/255 instead:
            // visually imperceptible, but still able to swallow desktop mouse input.
            SetLayeredWindowAttributes(_window, 0, 1, LwaAlpha);
            Hide();
            return true;
#else
            return false;
#endif
        }

        /// <summary>
        /// Positions the transparent shield over a Unity bottom-left-origin screen rectangle.
        /// </summary>
        public void ShowOverUnityScreenRect(Rect unityRect)
        {
#if UNITY_STANDALONE_WIN && !UNITY_EDITOR
            if (!IsReady || _parent == IntPtr.Zero) return;

            var left = Mathf.FloorToInt(unityRect.xMin);
            var top = Mathf.FloorToInt(Screen.height - unityRect.yMax);
            var width = Mathf.Max(1, Mathf.CeilToInt(unityRect.width));
            var height = Mathf.Max(1, Mathf.CeilToInt(unityRect.height));

            var clientPoint = new Point { X = left, Y = top };
            if (!ScreenToClient(_parent, ref clientPoint)) return;

            SetWindowPos(
                _window,
                HwndTop,
                clientPoint.X,
                clientPoint.Y,
                width,
                height,
                SwpNoActivate | SwpShowWindow);

            if (!_visible)
            {
                ShowWindow(_window, SwShowNoActivate);
                _visible = true;
            }
#endif
        }

        public void Hide()
        {
#if UNITY_STANDALONE_WIN && !UNITY_EDITOR
            if (_window == IntPtr.Zero || !_visible) return;
            ShowWindow(_window, SwHide);
            _visible = false;
#endif
        }

        public void Dispose()
        {
#if UNITY_STANDALONE_WIN && !UNITY_EDITOR
            DisposeWindowOnly();
            if (_classRegistered)
            {
                UnregisterClass(_className, _instance);
                _classRegistered = false;
            }
#endif
        }

#if UNITY_STANDALONE_WIN && !UNITY_EDITOR
        private void DisposeWindowOnly()
        {
            if (_window != IntPtr.Zero)
            {
                DestroyWindow(_window);
                _window = IntPtr.Zero;
            }
            _visible = false;
            _parent = IntPtr.Zero;
        }

        private IntPtr WindowProcedure(IntPtr hWnd, uint msg, IntPtr wParam, IntPtr lParam)
        {
            switch (msg)
            {
                case WmMouseActivate:
                    return new IntPtr(MaNoActivate);
                case WmNcHitTest:
                    return new IntPtr(HtClient);
                case WmEraseBkgnd:
                    return new IntPtr(1);
                default:
                    return DefWindowProc(hWnd, msg, wParam, lParam);
            }
        }
#else
        private void DisposeWindowOnly() { }
#endif
    }
}
