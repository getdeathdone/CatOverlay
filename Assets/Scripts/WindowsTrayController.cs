using System;
using System.Runtime.InteropServices;
using UnityEngine;

public sealed class WindowsTrayController : MonoBehaviour
{
    private const int TrayIconId = 1;
    private const int CallbackMessage = 0x8000 + 424;
    private const int WmLButtonUp = 0x0202;
    private const int WmLButtonDoubleClick = 0x0203;
    private const int WmRButtonUp = 0x0205;
    private const int WmCommand = 0x0111;
    private const int GwlpWndProc = -4;
    private const int GclpHIcon = -14;
    private const int GclpHIconSmall = -34;
    private const int ImageIcon = 1;
    private const int LrDefaultSize = 0x00000040;
    private const int LrShared = 0x00008000;
    private const uint MfString = 0x00000000;
    private const uint MfSeparator = 0x00000800;
    private const uint MfChecked = 0x00000008;
    private const uint TpmRightButton = 0x0002;
    private const int MenuRestore = 1001;
    private const int MenuAlwaysOnTop = 1002;
    private const int MenuExit = 1003;
    private const uint NimAdd = 0x00000000;
    private const uint NimDelete = 0x00000002;
    private const uint NifMessage = 0x00000001;
    private const uint NifIcon = 0x00000002;
    private const uint NifTip = 0x00000004;
    private const int IdiApplication = 32512;

    private WindowsOverlay overlay;
    private IntPtr windowHandle;
    private IntPtr originalWndProc;
    private WndProcDelegate wndProcDelegate;
    private bool trayIconAdded;
    private bool minimizedToTray;

    public bool IsMinimizedToTray => minimizedToTray;
    public event Action RestoreRequested;

    public void Initialize(WindowsOverlay windowsOverlay)
    {
        overlay = windowsOverlay;

        #if !UNITY_EDITOR && UNITY_STANDALONE_WIN
        windowHandle = overlay.GetWindowHandle();
        if (windowHandle == IntPtr.Zero)
        {
            return;
        }

        wndProcDelegate = WndProc;
        originalWndProc = SetWindowLongPtr(windowHandle, GwlpWndProc, Marshal.GetFunctionPointerForDelegate(wndProcDelegate));
        AddTrayIcon();
        #endif
    }

    public void MinimizeToTray()
    {
        #if !UNITY_EDITOR && UNITY_STANDALONE_WIN
        if (overlay == null)
        {
            return;
        }

        if (!trayIconAdded)
        {
            AddTrayIcon();
        }

        minimizedToTray = true;
        overlay.HideWindow();
        #endif
    }

    public void RestoreFromTray()
    {
        #if !UNITY_EDITOR && UNITY_STANDALONE_WIN
        if (overlay == null)
        {
            return;
        }

        minimizedToTray = false;
        overlay.ShowWindowFromTray();
        RestoreRequested?.Invoke();
        #endif
    }

    private void OnDestroy()
    {
        #if !UNITY_EDITOR && UNITY_STANDALONE_WIN
        RemoveTrayIcon();

        if (windowHandle != IntPtr.Zero && originalWndProc != IntPtr.Zero)
        {
            SetWindowLongPtr(windowHandle, GwlpWndProc, originalWndProc);
            originalWndProc = IntPtr.Zero;
        }
        #endif
    }

    private void AddTrayIcon()
    {
        #if !UNITY_EDITOR && UNITY_STANDALONE_WIN
        if (trayIconAdded || windowHandle == IntPtr.Zero)
        {
            return;
        }

        var data = CreateNotifyIconData();
        data.uFlags = NifMessage | NifIcon | NifTip;
        data.uCallbackMessage = CallbackMessage;
        data.hIcon = GetApplicationIcon();
        data.szTip = "Animal Overlay";
        Shell_NotifyIcon(NimAdd, ref data);
        trayIconAdded = true;
        #endif
    }

    private void RemoveTrayIcon()
    {
        #if !UNITY_EDITOR && UNITY_STANDALONE_WIN
        if (!trayIconAdded || windowHandle == IntPtr.Zero)
        {
            return;
        }

        var data = CreateNotifyIconData();
        Shell_NotifyIcon(NimDelete, ref data);
        trayIconAdded = false;
        #endif
    }

    private NotifyIconData CreateNotifyIconData()
    {
        return new NotifyIconData
        {
            cbSize = Marshal.SizeOf<NotifyIconData>(),
            hWnd = windowHandle,
            uID = TrayIconId
        };
    }

    private IntPtr WndProc(IntPtr hWnd, uint msg, IntPtr wParam, IntPtr lParam)
    {
        if (msg == CallbackMessage)
        {
            int mouseMessage = lParam.ToInt32();
            if (mouseMessage == WmLButtonUp || mouseMessage == WmLButtonDoubleClick)
            {
                RestoreFromTray();
                return IntPtr.Zero;
            }

            if (mouseMessage == WmRButtonUp)
            {
                ShowContextMenu();
                return IntPtr.Zero;
            }
        }

        if (msg == WmCommand)
        {
            int commandId = wParam.ToInt32() & 0xFFFF;
            if (commandId == MenuRestore)
            {
                RestoreFromTray();
                return IntPtr.Zero;
            }

            if (commandId == MenuExit)
            {
                Application.Quit();
                return IntPtr.Zero;
            }

            if (commandId == MenuAlwaysOnTop && overlay != null)
            {
                overlay.SetTopMost(!overlay.IsTopMost);
                return IntPtr.Zero;
            }
        }

        return originalWndProc != IntPtr.Zero
            ? CallWindowProc(originalWndProc, hWnd, msg, wParam, lParam)
            : DefWindowProc(hWnd, msg, wParam, lParam);
    }

    private void ShowContextMenu()
    {
        #if !UNITY_EDITOR && UNITY_STANDALONE_WIN
        if (windowHandle == IntPtr.Zero || !GetCursorPos(out var point))
        {
            return;
        }

        IntPtr menu = CreatePopupMenu();
        if (menu == IntPtr.Zero)
        {
            return;
        }

        AppendMenu(menu, MfString, new IntPtr(MenuRestore), "Restore");
        uint alwaysOnTopFlags = MfString | (overlay != null && overlay.IsTopMost ? MfChecked : 0);
        AppendMenu(menu, alwaysOnTopFlags, new IntPtr(MenuAlwaysOnTop), "Always on top");
        AppendMenu(menu, MfSeparator, IntPtr.Zero, string.Empty);
        AppendMenu(menu, MfString, new IntPtr(MenuExit), "Exit");
        SetForegroundWindow(windowHandle);
        TrackPopupMenu(menu, TpmRightButton, point.X, point.Y, 0, windowHandle, IntPtr.Zero);
        DestroyMenu(menu);
        #endif
    }

    private delegate IntPtr WndProcDelegate(IntPtr hWnd, uint msg, IntPtr wParam, IntPtr lParam);

    private IntPtr GetApplicationIcon()
    {
        #if !UNITY_EDITOR && UNITY_STANDALONE_WIN
        IntPtr icon = GetClassLongPtr(windowHandle, GclpHIconSmall);
        if (icon != IntPtr.Zero)
        {
            return icon;
        }

        icon = GetClassLongPtr(windowHandle, GclpHIcon);
        if (icon != IntPtr.Zero)
        {
            return icon;
        }

        icon = LoadImage(IntPtr.Zero, new IntPtr(IdiApplication), ImageIcon, 16, 16, LrDefaultSize | LrShared);
        if (icon != IntPtr.Zero)
        {
            return icon;
        }
        #endif

        return LoadIcon(IntPtr.Zero, new IntPtr(IdiApplication));
    }

    [StructLayout(LayoutKind.Sequential)]
    private struct Point
    {
        public int X;
        public int Y;
    }

    [StructLayout(LayoutKind.Sequential, CharSet = CharSet.Unicode)]
    private struct NotifyIconData
    {
        public int cbSize;
        public IntPtr hWnd;
        public int uID;
        public uint uFlags;
        public uint uCallbackMessage;
        public IntPtr hIcon;
        [MarshalAs(UnmanagedType.ByValTStr, SizeConst = 128)]
        public string szTip;
        public uint dwState;
        public uint dwStateMask;
        [MarshalAs(UnmanagedType.ByValTStr, SizeConst = 256)]
        public string szInfo;
        public uint uVersion;
        [MarshalAs(UnmanagedType.ByValTStr, SizeConst = 64)]
        public string szInfoTitle;
        public uint dwInfoFlags;
        public Guid guidItem;
        public IntPtr hBalloonIcon;
    }

    [DllImport("shell32.dll", CharSet = CharSet.Unicode)]
    private static extern bool Shell_NotifyIcon(uint dwMessage, ref NotifyIconData lpData);

    [DllImport("user32.dll", CharSet = CharSet.Unicode)]
    private static extern IntPtr LoadIcon(IntPtr hInstance, IntPtr lpIconName);

    [DllImport("user32.dll", CharSet = CharSet.Unicode)]
    private static extern IntPtr LoadImage(IntPtr hinst, IntPtr lpszName, int uType, int cxDesired, int cyDesired, int fuLoad);

    [DllImport("user32.dll")]
    private static extern bool GetCursorPos(out Point lpPoint);

    [DllImport("user32.dll")]
    private static extern IntPtr CreatePopupMenu();

    [DllImport("user32.dll", CharSet = CharSet.Unicode)]
    private static extern bool AppendMenu(IntPtr hMenu, uint uFlags, IntPtr uIDNewItem, string lpNewItem);

    [DllImport("user32.dll")]
    private static extern bool TrackPopupMenu(IntPtr hMenu, uint uFlags, int x, int y, int nReserved, IntPtr hWnd, IntPtr prcRect);

    [DllImport("user32.dll")]
    private static extern bool DestroyMenu(IntPtr hMenu);

    [DllImport("user32.dll")]
    private static extern bool SetForegroundWindow(IntPtr hWnd);

    [DllImport("user32.dll")]
    private static extern IntPtr CallWindowProc(IntPtr lpPrevWndFunc, IntPtr hWnd, uint msg, IntPtr wParam, IntPtr lParam);

    [DllImport("user32.dll")]
    private static extern IntPtr DefWindowProc(IntPtr hWnd, uint msg, IntPtr wParam, IntPtr lParam);

    [DllImport("user32.dll", EntryPoint = "SetWindowLong")]
    private static extern int SetWindowLong32(IntPtr hWnd, int nIndex, int dwNewLong);

    [DllImport("user32.dll", EntryPoint = "SetWindowLongPtr")]
    private static extern IntPtr SetWindowLongPtr64(IntPtr hWnd, int nIndex, IntPtr dwNewLong);

    [DllImport("user32.dll", EntryPoint = "GetClassLong")]
    private static extern uint GetClassLong32(IntPtr hWnd, int nIndex);

    [DllImport("user32.dll", EntryPoint = "GetClassLongPtr")]
    private static extern IntPtr GetClassLongPtr64(IntPtr hWnd, int nIndex);

    private static IntPtr SetWindowLongPtr(IntPtr hWnd, int nIndex, IntPtr dwNewLong)
    {
        return IntPtr.Size == 8
            ? SetWindowLongPtr64(hWnd, nIndex, dwNewLong)
            : new IntPtr(SetWindowLong32(hWnd, nIndex, dwNewLong.ToInt32()));
    }

    private static IntPtr GetClassLongPtr(IntPtr hWnd, int nIndex)
    {
        return IntPtr.Size == 8
            ? GetClassLongPtr64(hWnd, nIndex)
            : new IntPtr(GetClassLong32(hWnd, nIndex));
    }
}
