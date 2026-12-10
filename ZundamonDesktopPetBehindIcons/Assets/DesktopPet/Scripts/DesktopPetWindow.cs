using System;
using System.Diagnostics;
using System.Runtime.InteropServices;
using UnityEngine;

namespace ZundamonDesktopPet
{
    /// <summary>
    /// Embeds the Unity render window into the Windows desktop layer behind desktop icons.
    /// A separate fully transparent native shield is placed above the icon view only while
    /// the pointer is over the pet, preventing Explorer from stealing pet drags.
    /// Desktop icons get priority when the pointer is directly over an icon.
    /// </summary>
    [DefaultExecutionOrder(-1000)]
    [DisallowMultipleComponent]
    public sealed class DesktopPetWindow : MonoBehaviour
    {
        [Header("References")]
        [SerializeField] private ZundamonHitArea hitArea;
        [SerializeField] private ZundamonDragController dragController;

        [Header("Desktop Layer")]
        [SerializeField] private bool embedBehindDesktopIcons = true;
        [SerializeField] private bool createInputShield = true;
        [SerializeField] private bool desktopIconsHavePriority = true;
        [SerializeField] private float inputShieldPaddingPixels = 12f;
        [SerializeField, Range(0.01f, 0.20f)] private float iconHitTestInterval = 0.04f;

        private readonly EdgeButton _escape = new EdgeButton();
        private readonly EdgeButton _f8 = new EdgeButton();
        private readonly EdgeButton _f9 = new EdgeButton();

        private bool _directInteractionEnabled = true;
        private bool _cachedDesktopIconHit;
        private float _nextIconHitTestTime;

        private DesktopIconHitTester _iconHitTester;
        private DesktopInputShield _inputShield;

#if UNITY_STANDALONE_WIN && !UNITY_EDITOR
        private const int GwlStyle = -16;
        private const int GwlExStyle = -20;

        private const long WsChild = 0x40000000L;
        private const long WsPopup = unchecked((long)0x80000000);
        private const long WsCaption = 0x00C00000L;
        private const long WsThickFrame = 0x00040000L;
        private const long WsMinimizeBox = 0x00020000L;
        private const long WsMaximizeBox = 0x00010000L;
        private const long WsSysMenu = 0x00080000L;

        private const long WsExLayered = 0x00080000L;
        private const long WsExToolWindow = 0x00000080L;
        private const long WsExNoActivate = 0x08000000L;
        private const long WsExAppWindow = 0x00040000L;

        private const uint SwpFrameChanged = 0x0020;
        private const uint SwpShowWindow = 0x0040;
        private const uint SwpNoActivate = 0x0010;

        private const uint SmtoNormal = 0x0000;
        private const uint WorkerWSpawnMessage = 0x052C; // Undocumented Progman message used by wallpaper apps.

        private static readonly IntPtr HwndBottom = new IntPtr(1);

        [StructLayout(LayoutKind.Sequential)]
        private struct Margins
        {
            public int Left;
            public int Right;
            public int Top;
            public int Bottom;
        }

        [StructLayout(LayoutKind.Sequential)]
        private struct RectNative
        {
            public int Left;
            public int Top;
            public int Right;
            public int Bottom;
        }

        private delegate bool EnumWindowsProc(IntPtr hWnd, IntPtr lParam);

        [DllImport("user32.dll")]
        private static extern IntPtr GetActiveWindow();

        [DllImport("user32.dll")]
        private static extern bool IsWindow(IntPtr hWnd);

        [DllImport("user32.dll")]
        private static extern bool IsWindowVisible(IntPtr hWnd);

        [DllImport("user32.dll")]
        private static extern bool EnumWindows(EnumWindowsProc callback, IntPtr lParam);

        [DllImport("user32.dll", CharSet = CharSet.Unicode)]
        private static extern IntPtr FindWindow(string className, string windowName);

        [DllImport("user32.dll", CharSet = CharSet.Unicode)]
        private static extern IntPtr FindWindowEx(IntPtr parent, IntPtr childAfter, string className, string windowName);

        [DllImport("user32.dll")]
        private static extern uint GetWindowThreadProcessId(IntPtr hWnd, out uint processId);

        [DllImport("user32.dll", SetLastError = true)]
        private static extern IntPtr SetParent(IntPtr child, IntPtr newParent);

        [DllImport("user32.dll", EntryPoint = "GetWindowLongPtr")]
        private static extern IntPtr GetWindowLongPtr64(IntPtr hWnd, int index);

        [DllImport("user32.dll", EntryPoint = "SetWindowLongPtr")]
        private static extern IntPtr SetWindowLongPtr64(IntPtr hWnd, int index, IntPtr value);

        [DllImport("user32.dll", EntryPoint = "GetWindowLong")]
        private static extern int GetWindowLong32(IntPtr hWnd, int index);

        [DllImport("user32.dll", EntryPoint = "SetWindowLong")]
        private static extern int SetWindowLong32(IntPtr hWnd, int index, int value);

        [DllImport("user32.dll")]
        private static extern bool GetClientRect(IntPtr hWnd, out RectNative rect);

        [DllImport("user32.dll")]
        private static extern bool SetWindowPos(
            IntPtr hWnd,
            IntPtr insertAfter,
            int x,
            int y,
            int width,
            int height,
            uint flags);

        [DllImport("user32.dll", SetLastError = true)]
        private static extern IntPtr SendMessageTimeout(
            IntPtr hWnd,
            uint msg,
            IntPtr wParam,
            IntPtr lParam,
            uint flags,
            uint timeout,
            out IntPtr result);

        [DllImport("dwmapi.dll")]
        private static extern int DwmExtendFrameIntoClientArea(IntPtr hWnd, ref Margins margins);

        private IntPtr _unityWindow;
        private IntPtr _progman;
        private IntPtr _desktopIconHost;
        private IntPtr _desktopDefView;
        private IntPtr _desktopListView;
        private IntPtr _wallpaperHost;
        private bool _attachedBehindIcons;

        private static long ReadWindowLong(IntPtr hWnd, int index)
        {
            return IntPtr.Size == 8
                ? GetWindowLongPtr64(hWnd, index).ToInt64()
                : GetWindowLong32(hWnd, index);
        }

        private static void WriteWindowLong(IntPtr hWnd, int index, long value)
        {
            if (IntPtr.Size == 8)
            {
                SetWindowLongPtr64(hWnd, index, new IntPtr(value));
            }
            else
            {
                SetWindowLong32(hWnd, index, unchecked((int)value));
            }
        }
#endif

        private void Awake()
        {
            Application.runInBackground = true;
            Application.targetFrameRate = 60;

            if (hitArea == null) hitArea = FindFirstObjectByType<ZundamonHitArea>();
            if (dragController == null) dragController = FindFirstObjectByType<ZundamonDragController>();

            var camera = Camera.main;
            if (camera != null)
            {
                camera.clearFlags = CameraClearFlags.SolidColor;
                camera.backgroundColor = new Color(0f, 0f, 0f, 0f);
            }

            DesktopInteractionState.Reset();
        }

        private void Start()
        {
#if UNITY_STANDALONE_WIN && !UNITY_EDITOR
            if (embedBehindDesktopIcons)
            {
                AttachBehindDesktopIcons();
            }
#endif
        }

        private void Update()
        {
            if (_escape.Rising(NativeMouse.IsDown(NativeMouse.VkEscape)))
            {
                Application.Quit();
            }

            // F8 retries desktop attachment. Useful after Explorer/layout changes.
            if (_f8.Rising(NativeMouse.IsDown(NativeMouse.VkF8)))
            {
#if UNITY_STANDALONE_WIN && !UNITY_EDITOR
                AttachBehindDesktopIcons();
#endif
            }

            // F9 disables only direct click/drag capture. Gaze and natural mouse reactions remain active.
            if (_f9.Rising(NativeMouse.IsDown(NativeMouse.VkF9)))
            {
                _directInteractionEnabled = !_directInteractionEnabled;
                if (!_directInteractionEnabled) _inputShield?.Hide();
            }

            UpdateInteractionRouting();
        }

        private void UpdateInteractionRouting()
        {
            var pointerOverPet = hitArea != null && hitArea.IsCursorOverPet();
            var dragging = dragController != null && dragController.IsDragging;

            var pointerOverDesktopIcon = false;

#if UNITY_STANDALONE_WIN && !UNITY_EDITOR
            if (desktopIconsHavePriority && pointerOverPet && _iconHitTester != null && _iconHitTester.IsReady)
            {
                if (Time.unscaledTime >= _nextIconHitTestTime)
                {
                    _cachedDesktopIconHit = _iconHitTester.IsPointOverDesktopIcon(
                        NativeMouse.GetWindowsScreenPositionTopLeft());
                    _nextIconHitTestTime = Time.unscaledTime + iconHitTestInterval;
                }

                pointerOverDesktopIcon = _cachedDesktopIconHit;
            }
            else
            {
                _cachedDesktopIconHit = false;
            }
#endif

            var effectiveDirectInteraction = _directInteractionEnabled;

#if UNITY_STANDALONE_WIN && !UNITY_EDITOR
            // When desktop-icon priority or the input shield is requested, fail safe: if the
            // corresponding native helper could not be created, do not steal desktop clicks.
            if (desktopIconsHavePriority && (_iconHitTester == null || !_iconHitTester.IsReady))
            {
                effectiveDirectInteraction = false;
            }

            if (createInputShield && (_inputShield == null || !_inputShield.IsReady))
            {
                effectiveDirectInteraction = false;
            }
#endif

            DesktopInteractionState.PointerOverPet = pointerOverPet;
            DesktopInteractionState.PointerOverDesktopIcon = pointerOverDesktopIcon;
            DesktopInteractionState.DirectInteractionEnabled = effectiveDirectInteraction;

#if UNITY_STANDALONE_WIN && !UNITY_EDITOR
            if (_inputShield == null || !_inputShield.IsReady)
            {
                return;
            }

            var shouldCapture = createInputShield &&
                                effectiveDirectInteraction &&
                                (dragging || (pointerOverPet && !pointerOverDesktopIcon));

            if (shouldCapture && hitArea != null)
            {
                _inputShield.ShowOverUnityScreenRect(hitArea.GetUnityScreenRect(inputShieldPaddingPixels));
            }
            else
            {
                _inputShield.Hide();
            }
#endif
        }

#if UNITY_STANDALONE_WIN && !UNITY_EDITOR
        private bool AttachBehindDesktopIcons()
        {
            _inputShield?.Dispose();
            _inputShield = null;

            _iconHitTester?.Dispose();
            _iconHitTester = null;

            if (_unityWindow == IntPtr.Zero || !IsWindow(_unityWindow))
            {
                _unityWindow = FindCurrentProcessWindow();
            }

            if (_unityWindow == IntPtr.Zero)
            {
                UnityEngine.Debug.LogWarning("Zundamon Desktop Pet: Unity window handle was not found.");
                return false;
            }

            if (!DiscoverDesktopWindows())
            {
                UnityEngine.Debug.LogWarning("Zundamon Desktop Pet: Explorer desktop windows were not found.");
                return false;
            }

            var renderParent = _wallpaperHost != IntPtr.Zero ? _wallpaperHost : _progman;
            if (renderParent == IntPtr.Zero)
            {
                UnityEngine.Debug.LogWarning("Zundamon Desktop Pet: wallpaper host was not found.");
                return false;
            }

            var style = ReadWindowLong(_unityWindow, GwlStyle);
            style &= ~WsPopup;
            style &= ~WsCaption;
            style &= ~WsThickFrame;
            style &= ~WsMinimizeBox;
            style &= ~WsMaximizeBox;
            style &= ~WsSysMenu;
            style |= WsChild;
            WriteWindowLong(_unityWindow, GwlStyle, style);

            var exStyle = ReadWindowLong(_unityWindow, GwlExStyle);
            exStyle |= WsExLayered | WsExToolWindow | WsExNoActivate;
            exStyle &= ~WsExAppWindow;
            WriteWindowLong(_unityWindow, GwlExStyle, exStyle);

            SetParent(_unityWindow, renderParent);

            var margins = new Margins { Left = -1, Right = -1, Top = -1, Bottom = -1 };
            DwmExtendFrameIntoClientArea(_unityWindow, ref margins);

            if (GetClientRect(renderParent, out var rect))
            {
                var width = Mathf.Max(1, rect.Right - rect.Left);
                var height = Mathf.Max(1, rect.Bottom - rect.Top);

                SetWindowPos(
                    _unityWindow,
                    HwndBottom,
                    0,
                    0,
                    width,
                    height,
                    SwpNoActivate | SwpFrameChanged | SwpShowWindow);
            }

            _iconHitTester = new DesktopIconHitTester();
            if (_desktopListView != IntPtr.Zero)
            {
                _iconHitTester.Initialize(_desktopListView);
            }

            if (createInputShield && _desktopIconHost != IntPtr.Zero)
            {
                _inputShield = new DesktopInputShield();
                if (!_inputShield.Initialize(_desktopIconHost))
                {
                    _inputShield.Dispose();
                    _inputShield = null;
                    UnityEngine.Debug.LogWarning(
                        "Zundamon Desktop Pet: input shield could not be created. " +
                        "The pet still reacts to the mouse, but dragging may also affect the desktop underneath.");
                }
            }

            _attachedBehindIcons = true;
            UnityEngine.Debug.Log(
                "Zundamon Desktop Pet: attached behind desktop icons. " +
                "F8 = reattach, F9 = direct interaction on/off, Esc = quit.");
            return true;
        }

        private bool DiscoverDesktopWindows()
        {
            _progman = FindWindow("Progman", null);
            if (_progman == IntPtr.Zero) return false;

            // Ask Explorer to create the WorkerW wallpaper layer if needed.
            SendMessageTimeout(
                _progman,
                WorkerWSpawnMessage,
                new IntPtr(0xD),
                new IntPtr(0x1),
                SmtoNormal,
                1000,
                out _);

            SendMessageTimeout(
                _progman,
                WorkerWSpawnMessage,
                new IntPtr(0xD),
                IntPtr.Zero,
                SmtoNormal,
                1000,
                out _);

            _desktopIconHost = IntPtr.Zero;
            _desktopDefView = IntPtr.Zero;
            _desktopListView = IntPtr.Zero;
            _wallpaperHost = IntPtr.Zero;

            EnumWindows((topLevel, _) =>
            {
                var defView = FindWindowEx(topLevel, IntPtr.Zero, "SHELLDLL_DefView", null);
                if (defView == IntPtr.Zero) return true;

                _desktopIconHost = topLevel;
                _desktopDefView = defView;
                _desktopListView = FindWindowEx(defView, IntPtr.Zero, "SysListView32", null);

                // The next WorkerW top-level sibling is the conventional wallpaper layer behind icons.
                _wallpaperHost = FindWindowEx(IntPtr.Zero, topLevel, "WorkerW", null);
                return false;
            }, IntPtr.Zero);

            // Some Explorer layouts host SHELLDLL_DefView directly under Progman.
            if (_desktopIconHost == IntPtr.Zero)
            {
                var defView = FindWindowEx(_progman, IntPtr.Zero, "SHELLDLL_DefView", null);
                if (defView != IntPtr.Zero)
                {
                    _desktopIconHost = _progman;
                    _desktopDefView = defView;
                    _desktopListView = FindWindowEx(defView, IntPtr.Zero, "SysListView32", null);
                }
            }

            // Fallback: Progman itself can still be used as the render parent.
            if (_wallpaperHost == IntPtr.Zero)
            {
                _wallpaperHost = _progman;
            }

            return _desktopIconHost != IntPtr.Zero && _wallpaperHost != IntPtr.Zero;
        }

        private static IntPtr FindCurrentProcessWindow()
        {
            var active = GetActiveWindow();
            var processId = (uint)Process.GetCurrentProcess().Id;

            if (active != IntPtr.Zero)
            {
                GetWindowThreadProcessId(active, out var activeProcessId);
                if (activeProcessId == processId) return active;
            }

            var main = Process.GetCurrentProcess().MainWindowHandle;
            if (main != IntPtr.Zero) return main;

            var found = IntPtr.Zero;
            EnumWindows((hWnd, _) =>
            {
                if (!IsWindowVisible(hWnd)) return true;
                GetWindowThreadProcessId(hWnd, out var candidateProcessId);
                if (candidateProcessId != processId) return true;

                found = hWnd;
                return false;
            }, IntPtr.Zero);

            return found;
        }
#endif

        private void OnDestroy()
        {
            _inputShield?.Dispose();
            _inputShield = null;

            _iconHitTester?.Dispose();
            _iconHitTester = null;

            DesktopInteractionState.Reset();
        }
    }
}
