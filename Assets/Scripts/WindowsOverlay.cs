using System;
using System.Collections;
using System.Runtime.InteropServices;
using UnityEngine;

public sealed class WindowsOverlay : MonoBehaviour
{
    private const int GwlStyle = -16;
    private const int GwlExStyle = -20;
    private const uint SpiGetWorkArea = 0x0030;
    private const uint MonitorDefaultToNearest = 0x00000002;
    private const long WsPopup = 0x80000000L;
    private const long WsVisible = 0x10000000L;
    private const int WsExTopMost = 0x00000008;
    private const int WsExLayered = 0x00080000;
    private const int WsExTransparent = 0x00000020;
    private const int WsExToolWindow = 0x00000080;
    private const int WsExAppWindow = 0x00040000;
    private const uint TransparentColorKey = 0x00000000;
    private const uint LwaColorKey = 0x00000001;
    private const uint SwpNoMove = 0x0002;
    private const uint SwpNoSize = 0x0001;
    private const uint SwpNoActivate = 0x0010;
    private const uint SwpFrameChanged = 0x0020;
    private const uint SwpShowWindow = 0x0040;
    private const int SwHide = 0;
    private const int SwShowNoActivate = 4;

    private static readonly IntPtr HwndTopMost = new IntPtr(-1);
    private static readonly IntPtr HwndNoTopMost = new IntPtr(-2);

    private IntPtr windowHandle;
    private RectInt overlayWorkArea;
    private bool isClickThrough;
    private bool isTopMost;

    public bool IsClickThrough => isClickThrough;
    public bool IsTopMost => isTopMost;

    public void Initialize()
    {
        Application.runInBackground = true;

        #if !UNITY_EDITOR && UNITY_STANDALONE_WIN
        overlayWorkArea = GetWindowsWorkArea();
        Screen.fullScreenMode = FullScreenMode.Windowed;
        Screen.SetResolution(overlayWorkArea.width, overlayWorkArea.height, false);
        StartCoroutine(ConfigureWindowAfterUnityCreatesIt());
        #endif
    }

    public void SetTopMost(bool enabled)
    {
        isTopMost = enabled;

        #if !UNITY_EDITOR && UNITY_STANDALONE_WIN
        if (windowHandle == IntPtr.Zero)
        {
            windowHandle = ResolveWindowHandle();
        }

        SetWindowPos(
            windowHandle,
            GetTopMostInsertAfter(),
            0,
            0,
            0,
            0,
            SwpNoMove | SwpNoSize | SwpNoActivate | SwpShowWindow);
        #endif
    }

    public void SetClickThrough(bool enabled)
    {
        isClickThrough = enabled;

        #if !UNITY_EDITOR && UNITY_STANDALONE_WIN
        if (windowHandle == IntPtr.Zero)
        {
            windowHandle = ResolveWindowHandle();
        }

        ApplyOverlayWindowStyles(enabled);
        #endif
    }

    public bool IsHotkeyPressed()
    {
        #if UNITY_STANDALONE_WIN || UNITY_EDITOR_WIN
        bool ctrl = (GetAsyncKeyState(0x11) & 0x8000) != 0;
        bool alt = (GetAsyncKeyState(0x12) & 0x8000) != 0;
        bool p = (GetAsyncKeyState(0x50) & 0x8000) != 0;
        return ctrl && alt && p;
        #else
        return false;
        #endif
    }

    public bool IsTrayHotkeyPressed()
    {
        return IsGlobalTrayHotkeyPressed();
    }

    public static bool IsGlobalTrayHotkeyPressed()
    {
        #if UNITY_STANDALONE_WIN || UNITY_EDITOR_WIN
        return (GetAsyncKeyState(0x54) & 0x8000) != 0;
        #else
        return false;
        #endif
    }

    public IntPtr GetWindowHandle()
    {
        #if !UNITY_EDITOR && UNITY_STANDALONE_WIN
        if (windowHandle == IntPtr.Zero)
        {
            windowHandle = ResolveWindowHandle();
        }

        return windowHandle;
        #else
        return IntPtr.Zero;
        #endif
    }

    public void HideWindow()
    {
        #if !UNITY_EDITOR && UNITY_STANDALONE_WIN
        if (GetWindowHandle() != IntPtr.Zero)
        {
            ShowWindow(windowHandle, SwHide);
        }
        #endif
    }

    public void ShowWindowFromTray()
    {
        #if !UNITY_EDITOR && UNITY_STANDALONE_WIN
        if (GetWindowHandle() == IntPtr.Zero)
        {
            return;
        }

        PrepareHiddenOverlayWindow();
        ShowWindow(windowHandle, SwShowNoActivate);
        ApplyTransparentFrame();
        ApplyOverlayWindowStyles(isClickThrough);
        SetTopMost(true);
        #endif
    }

    public Vector2 GetCursorScreenPosition()
    {
        #if !UNITY_EDITOR && UNITY_STANDALONE_WIN
        if (GetCursorPos(out var point))
        {
            return ScreenPointToOverlay(point);
        }
        #endif

        return Input.mousePosition;
    }

    public void MoveToMonitorUnderCursor()
    {
        #if !UNITY_EDITOR && UNITY_STANDALONE_WIN
        if (!GetCursorPos(out var point))
        {
            return;
        }

        RectInt nextWorkArea = GetMonitorWorkArea(point);
        if (IsSameRect(nextWorkArea, overlayWorkArea))
        {
            return;
        }

        MoveWindowToWorkArea(nextWorkArea);
        #endif
    }

    private IEnumerator ConfigureWindowAfterUnityCreatesIt()
    {
        #if !UNITY_EDITOR && UNITY_STANDALONE_WIN
        yield return null;
        yield return new WaitForEndOfFrame();

        windowHandle = ResolveWindowHandle();
        ApplyBorderlessFullscreenWindow();
        ApplyTransparentFrame();
        ApplyOverlayWindowStyles(false);
        SetTopMost(true);

        yield return null;
        ApplyBorderlessFullscreenWindow();
        ApplyOverlayWindowStyles(isClickThrough);
        #else
        yield break;
        #endif
    }

    private void ApplyTransparentFrame()
    {
        #if !UNITY_EDITOR && UNITY_STANDALONE_WIN
        if (windowHandle == IntPtr.Zero)
        {
            return;
        }

        ApplyColorKeyTransparency();
        #endif
    }

    private void ApplyBorderlessFullscreenWindow()
    {
        #if !UNITY_EDITOR && UNITY_STANDALONE_WIN
        if (windowHandle == IntPtr.Zero)
        {
            return;
        }

        overlayWorkArea = GetWindowsWorkArea();
        SetWindowLongPtr(windowHandle, GwlStyle, new IntPtr(WsPopup | WsVisible));
        Screen.SetResolution(overlayWorkArea.width, overlayWorkArea.height, false);
        SetWindowPos(
            windowHandle,
            GetTopMostInsertAfter(),
            overlayWorkArea.x,
            overlayWorkArea.y,
            overlayWorkArea.width,
            overlayWorkArea.height,
            SwpNoActivate | SwpFrameChanged | SwpShowWindow);
        #endif
    }

    private void ApplyOverlayWindowStyles(bool clickThrough)
    {
        #if !UNITY_EDITOR && UNITY_STANDALONE_WIN
        if (windowHandle == IntPtr.Zero)
        {
            return;
        }

        var exStyle = GetWindowLongPtr(windowHandle, GwlExStyle).ToInt64();
        exStyle |= WsExLayered | WsExToolWindow;
        exStyle &= ~WsExAppWindow;

        if (isTopMost)
        {
            exStyle |= WsExTopMost;
        }
        else
        {
            exStyle &= ~WsExTopMost;
        }

        if (clickThrough)
        {
            exStyle |= WsExTransparent;
        }
        else
        {
            exStyle &= ~WsExTransparent;
        }

        SetWindowLongPtr(windowHandle, GwlExStyle, new IntPtr(exStyle));
        ApplyColorKeyTransparency();
        SetWindowPos(windowHandle, GetTopMostInsertAfter(), 0, 0, 0, 0, SwpNoMove | SwpNoSize | SwpNoActivate | SwpFrameChanged | SwpShowWindow);
        #endif
    }

    private void ApplyOverlayExtendedStyles(bool clickThrough)
    {
        #if !UNITY_EDITOR && UNITY_STANDALONE_WIN
        var exStyle = GetWindowLongPtr(windowHandle, GwlExStyle).ToInt64();
        exStyle |= WsExLayered | WsExToolWindow;
        exStyle &= ~WsExAppWindow;

        if (isTopMost)
        {
            exStyle |= WsExTopMost;
        }
        else
        {
            exStyle &= ~WsExTopMost;
        }

        if (clickThrough)
        {
            exStyle |= WsExTransparent;
        }
        else
        {
            exStyle &= ~WsExTransparent;
        }

        SetWindowLongPtr(windowHandle, GwlExStyle, new IntPtr(exStyle));
        ApplyColorKeyTransparency();
        #endif
    }

    private void ApplyColorKeyTransparency()
    {
        #if !UNITY_EDITOR && UNITY_STANDALONE_WIN
        SetLayeredWindowAttributes(windowHandle, TransparentColorKey, 0, LwaColorKey);
        #endif
    }

    private IntPtr ResolveWindowHandle()
    {
        #if !UNITY_EDITOR && UNITY_STANDALONE_WIN
        var handle = GetActiveWindow();
        if (handle != IntPtr.Zero)
        {
            return handle;
        }

        return FindWindow(null, Application.productName);
        #else
        return IntPtr.Zero;
        #endif
    }

    private RectInt GetWindowsWorkArea()
    {
        #if !UNITY_EDITOR && UNITY_STANDALONE_WIN
        if (SystemParametersInfo(SpiGetWorkArea, 0, out var rect, 0))
        {
            return new RectInt(rect.Left, rect.Top, rect.Right - rect.Left, rect.Bottom - rect.Top);
        }
        #endif

        return new RectInt(0, 0, Screen.width, Screen.height);
    }

    private RectInt GetMonitorWorkArea(Point point)
    {
        #if !UNITY_EDITOR && UNITY_STANDALONE_WIN
        IntPtr monitor = MonitorFromPoint(point, MonitorDefaultToNearest);
        var info = new MonitorInfo { Size = Marshal.SizeOf<MonitorInfo>() };
        if (monitor != IntPtr.Zero && GetMonitorInfo(monitor, ref info))
        {
            return new RectInt(info.Work.Left, info.Work.Top, info.Work.Right - info.Work.Left, info.Work.Bottom - info.Work.Top);
        }
        #endif

        return GetWindowsWorkArea();
    }

    private void ApplyWorkArea(RectInt workArea)
    {
        #if !UNITY_EDITOR && UNITY_STANDALONE_WIN
        overlayWorkArea = workArea;

        if (windowHandle == IntPtr.Zero)
        {
            windowHandle = ResolveWindowHandle();
        }

        SetWindowLongPtr(windowHandle, GwlStyle, new IntPtr(WsPopup | WsVisible));
        Screen.SetResolution(overlayWorkArea.width, overlayWorkArea.height, false);
        SetWindowPos(
            windowHandle,
            GetTopMostInsertAfter(),
            overlayWorkArea.x,
            overlayWorkArea.y,
            overlayWorkArea.width,
            overlayWorkArea.height,
            SwpNoActivate | SwpFrameChanged | SwpShowWindow);
        #endif
    }

    private void PrepareHiddenOverlayWindow()
    {
        #if !UNITY_EDITOR && UNITY_STANDALONE_WIN
        SetWindowLongPtr(windowHandle, GwlStyle, new IntPtr(WsPopup | WsVisible));
        ApplyOverlayExtendedStyles(isClickThrough);
        SetWindowPos(
            windowHandle,
            GetTopMostInsertAfter(),
            overlayWorkArea.x,
            overlayWorkArea.y,
            overlayWorkArea.width,
            overlayWorkArea.height,
            SwpNoActivate | SwpFrameChanged);
        #endif
    }

    private void MoveWindowToWorkArea(RectInt workArea)
    {
        #if !UNITY_EDITOR && UNITY_STANDALONE_WIN
        overlayWorkArea = workArea;

        if (windowHandle == IntPtr.Zero)
        {
            windowHandle = ResolveWindowHandle();
        }

        SetWindowLongPtr(windowHandle, GwlStyle, new IntPtr(WsPopup | WsVisible));
        SetWindowPos(
            windowHandle,
            GetTopMostInsertAfter(),
            overlayWorkArea.x,
            overlayWorkArea.y,
            overlayWorkArea.width,
            overlayWorkArea.height,
            SwpNoActivate | SwpFrameChanged | SwpShowWindow);
        ApplyOverlayWindowStyles(isClickThrough);
        #endif
    }

    private IntPtr GetTopMostInsertAfter()
    {
        return isTopMost ? HwndTopMost : HwndNoTopMost;
    }

    private Vector2 ScreenPointToOverlay(Point point)
    {
        return new Vector2(point.X - overlayWorkArea.x, overlayWorkArea.height - (point.Y - overlayWorkArea.y));
    }

    private bool IsSameRect(RectInt a, RectInt b)
    {
        return a.x == b.x
            && a.y == b.y
            && a.width == b.width
            && a.height == b.height;
    }

    #if UNITY_STANDALONE_WIN || UNITY_EDITOR_WIN
    [StructLayout(LayoutKind.Sequential)]
    private struct WinRect
    {
        public int Left;
        public int Top;
        public int Right;
        public int Bottom;
    }

    [StructLayout(LayoutKind.Sequential)]
    private struct MonitorInfo
    {
        public int Size;
        public WinRect Monitor;
        public WinRect Work;
        public uint Flags;
    }

    [StructLayout(LayoutKind.Sequential)]
    private struct Point
    {
        public int X;
        public int Y;
    }

    [DllImport("user32.dll")]
    private static extern IntPtr GetActiveWindow();

    [DllImport("user32.dll")]
    private static extern bool GetCursorPos(out Point lpPoint);

    [DllImport("user32.dll")]
    private static extern bool ShowWindow(IntPtr hWnd, int nCmdShow);

    [DllImport("user32.dll")]
    private static extern IntPtr MonitorFromPoint(Point pt, uint dwFlags);

    [DllImport("user32.dll", CharSet = CharSet.Auto)]
    private static extern bool GetMonitorInfo(IntPtr hMonitor, ref MonitorInfo lpmi);

    [DllImport("user32.dll", SetLastError = true)]
    private static extern IntPtr FindWindow(string lpClassName, string lpWindowName);

    [DllImport("user32.dll")]
    private static extern bool SetWindowPos(IntPtr hWnd, IntPtr hWndInsertAfter, int x, int y, int cx, int cy, uint flags);

    [DllImport("user32.dll", SetLastError = true)]
    private static extern bool SystemParametersInfo(uint uiAction, uint uiParam, out WinRect pvParam, uint fWinIni);

    [DllImport("user32.dll")]
    private static extern bool SetLayeredWindowAttributes(IntPtr hwnd, uint crKey, byte bAlpha, uint dwFlags);

    [DllImport("user32.dll")]
    private static extern short GetAsyncKeyState(int virtualKey);

    [DllImport("user32.dll", EntryPoint = "GetWindowLong")]
    private static extern int GetWindowLong32(IntPtr hWnd, int nIndex);

    [DllImport("user32.dll", EntryPoint = "GetWindowLongPtr")]
    private static extern IntPtr GetWindowLongPtr64(IntPtr hWnd, int nIndex);

    [DllImport("user32.dll", EntryPoint = "SetWindowLong")]
    private static extern int SetWindowLong32(IntPtr hWnd, int nIndex, int dwNewLong);

    [DllImport("user32.dll", EntryPoint = "SetWindowLongPtr")]
    private static extern IntPtr SetWindowLongPtr64(IntPtr hWnd, int nIndex, IntPtr dwNewLong);

    private static IntPtr GetWindowLongPtr(IntPtr hWnd, int nIndex)
    {
        return IntPtr.Size == 8 ? GetWindowLongPtr64(hWnd, nIndex) : new IntPtr(GetWindowLong32(hWnd, nIndex));
    }

    private static IntPtr SetWindowLongPtr(IntPtr hWnd, int nIndex, IntPtr dwNewLong)
    {
        return IntPtr.Size == 8
            ? SetWindowLongPtr64(hWnd, nIndex, dwNewLong)
            : new IntPtr(SetWindowLong32(hWnd, nIndex, dwNewLong.ToInt32()));
    }
    #endif
}
