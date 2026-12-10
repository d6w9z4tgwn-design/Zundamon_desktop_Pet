using System;
using System.Runtime.InteropServices;
using UnityEngine;

namespace ZundamonDesktopPet
{
    /// <summary>
    /// Hit-tests Windows desktop icons in Explorer's SysListView32.
    /// Because Explorer owns the list-view in another process, LVM_HITTEST needs a buffer
    /// allocated inside Explorer's process.
    /// </summary>
    public sealed class DesktopIconHitTester : IDisposable
    {
#if UNITY_STANDALONE_WIN && !UNITY_EDITOR
        private const uint ProcessVmOperation = 0x0008;
        private const uint ProcessVmRead = 0x0010;
        private const uint ProcessVmWrite = 0x0020;
        private const uint ProcessQueryInformation = 0x0400;

        private const uint MemCommit = 0x1000;
        private const uint MemReserve = 0x2000;
        private const uint MemRelease = 0x8000;
        private const uint PageReadWrite = 0x04;

        private const uint LvmFirst = 0x1000;
        private const uint LvmHitTest = LvmFirst + 18;
        private const uint LvhtOnItem = 0x000E;

        [StructLayout(LayoutKind.Sequential)]
        private struct Point
        {
            public int X;
            public int Y;
        }

        [StructLayout(LayoutKind.Sequential)]
        private struct LvHitTestInfo
        {
            public Point Pt;
            public uint Flags;
            public int Item;
            public int SubItem;
            public int Group;
        }

        [DllImport("user32.dll")]
        private static extern uint GetWindowThreadProcessId(IntPtr hWnd, out uint processId);

        [DllImport("user32.dll")]
        private static extern bool ScreenToClient(IntPtr hWnd, ref Point point);

        [DllImport("user32.dll", CharSet = CharSet.Unicode)]
        private static extern IntPtr SendMessage(IntPtr hWnd, uint msg, IntPtr wParam, IntPtr lParam);

        [DllImport("kernel32.dll", SetLastError = true)]
        private static extern IntPtr OpenProcess(uint desiredAccess, bool inheritHandle, uint processId);

        [DllImport("kernel32.dll", SetLastError = true)]
        private static extern bool CloseHandle(IntPtr handle);

        [DllImport("kernel32.dll", SetLastError = true)]
        private static extern IntPtr VirtualAllocEx(
            IntPtr process,
            IntPtr address,
            UIntPtr size,
            uint allocationType,
            uint protect);

        [DllImport("kernel32.dll", SetLastError = true)]
        private static extern bool VirtualFreeEx(IntPtr process, IntPtr address, UIntPtr size, uint freeType);

        [DllImport("kernel32.dll", SetLastError = true)]
        private static extern bool WriteProcessMemory(
            IntPtr process,
            IntPtr baseAddress,
            ref LvHitTestInfo buffer,
            UIntPtr size,
            out UIntPtr bytesWritten);

        [DllImport("kernel32.dll", SetLastError = true)]
        private static extern bool ReadProcessMemory(
            IntPtr process,
            IntPtr baseAddress,
            out LvHitTestInfo buffer,
            UIntPtr size,
            out UIntPtr bytesRead);

        private IntPtr _listView;
        private IntPtr _explorerProcess;
        private IntPtr _remoteBuffer;
        private readonly int _bufferSize = Marshal.SizeOf<LvHitTestInfo>();
#endif

        public bool IsReady
        {
            get
            {
#if UNITY_STANDALONE_WIN && !UNITY_EDITOR
                return _listView != IntPtr.Zero && _explorerProcess != IntPtr.Zero && _remoteBuffer != IntPtr.Zero;
#else
                return false;
#endif
            }
        }

        public bool Initialize(IntPtr desktopListView)
        {
            Dispose();

#if UNITY_STANDALONE_WIN && !UNITY_EDITOR
            if (desktopListView == IntPtr.Zero) return false;

            GetWindowThreadProcessId(desktopListView, out var processId);
            if (processId == 0) return false;

            var access = ProcessVmOperation | ProcessVmRead | ProcessVmWrite | ProcessQueryInformation;
            _explorerProcess = OpenProcess(access, false, processId);
            if (_explorerProcess == IntPtr.Zero) return false;

            _remoteBuffer = VirtualAllocEx(
                _explorerProcess,
                IntPtr.Zero,
                new UIntPtr((uint)_bufferSize),
                MemCommit | MemReserve,
                PageReadWrite);

            if (_remoteBuffer == IntPtr.Zero)
            {
                CloseHandle(_explorerProcess);
                _explorerProcess = IntPtr.Zero;
                return false;
            }

            _listView = desktopListView;
            return true;
#else
            return false;
#endif
        }

        /// <summary>
        /// screenPointTopLeft is an absolute Windows screen coordinate (top-left origin).
        /// </summary>
        public bool IsPointOverDesktopIcon(Vector2 screenPointTopLeft)
        {
#if UNITY_STANDALONE_WIN && !UNITY_EDITOR
            if (!IsReady) return false;

            var point = new Point
            {
                X = Mathf.RoundToInt(screenPointTopLeft.x),
                Y = Mathf.RoundToInt(screenPointTopLeft.y)
            };

            if (!ScreenToClient(_listView, ref point)) return false;

            var info = new LvHitTestInfo
            {
                Pt = point,
                Flags = 0,
                Item = -1,
                SubItem = 0,
                Group = 0
            };

            var size = new UIntPtr((uint)_bufferSize);
            if (!WriteProcessMemory(_explorerProcess, _remoteBuffer, ref info, size, out _)) return false;

            var result = SendMessage(_listView, LvmHitTest, IntPtr.Zero, _remoteBuffer);
            if (result.ToInt64() < 0) return false;

            if (!ReadProcessMemory(_explorerProcess, _remoteBuffer, out var returned, size, out _))
            {
                return result.ToInt64() >= 0;
            }

            return returned.Item >= 0 && (returned.Flags & LvhtOnItem) != 0;
#else
            return false;
#endif
        }

        public void Dispose()
        {
#if UNITY_STANDALONE_WIN && !UNITY_EDITOR
            if (_remoteBuffer != IntPtr.Zero && _explorerProcess != IntPtr.Zero)
            {
                VirtualFreeEx(_explorerProcess, _remoteBuffer, UIntPtr.Zero, MemRelease);
            }

            if (_explorerProcess != IntPtr.Zero)
            {
                CloseHandle(_explorerProcess);
            }

            _remoteBuffer = IntPtr.Zero;
            _explorerProcess = IntPtr.Zero;
            _listView = IntPtr.Zero;
#endif
        }
    }
}
