using System.Runtime.InteropServices;
using UnityEngine;

namespace ZundamonDesktopPet
{
    public static class NativeMouse
    {
#if UNITY_STANDALONE_WIN && !UNITY_EDITOR
        [StructLayout(LayoutKind.Sequential)]
        private struct Point
        {
            public int X;
            public int Y;
        }

        [DllImport("user32.dll")]
        private static extern bool GetCursorPos(out Point point);

        [DllImport("user32.dll")]
        private static extern short GetAsyncKeyState(int virtualKey);
#endif

        public const int VkLeftButton = 0x01;
        public const int VkEscape = 0x1B;
        public const int VkF8 = 0x77;
        public const int VkF9 = 0x78;

        public static Vector2 GetWindowsScreenPositionTopLeft()
        {
#if UNITY_STANDALONE_WIN && !UNITY_EDITOR
            if (GetCursorPos(out var point))
            {
                return new Vector2(point.X, point.Y);
            }
            return Vector2.zero;
#else
            var p = Input.mousePosition;
            return new Vector2(p.x, Screen.height - p.y);
#endif
        }

        public static Vector2 GetUnityScreenPosition()
        {
#if UNITY_STANDALONE_WIN && !UNITY_EDITOR
            if (GetCursorPos(out var point))
            {
                return new Vector2(point.X, Screen.height - point.Y);
            }
            return Vector2.zero;
#else
            return Input.mousePosition;
#endif
        }

        public static bool IsDown(int virtualKey)
        {
#if UNITY_STANDALONE_WIN && !UNITY_EDITOR
            return (GetAsyncKeyState(virtualKey) & 0x8000) != 0;
#else
            switch (virtualKey)
            {
                case VkLeftButton: return Input.GetMouseButton(0);
                case VkEscape: return Input.GetKey(KeyCode.Escape);
                case VkF8: return Input.GetKey(KeyCode.F8);
                case VkF9: return Input.GetKey(KeyCode.F9);
                default: return false;
            }
#endif
        }
    }
}
