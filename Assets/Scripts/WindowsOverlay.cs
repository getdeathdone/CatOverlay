using System;
using System.Runtime.InteropServices;
using UnityEngine;

public sealed class WindowsOverlay : MonoBehaviour
{
    private const int GwlExStyle = -20;
    private const int WsExLayered = 0x00080000;
    private const int WsExTransparent = 0x00000020;
    private const uint LwaAlpha = 0x00000002;
    private const uint SwpNoMove = 0x0002;
    private const uint SwpNoSize = 0x0001;
    private const uint SwpNoActivate = 0x0010;
    private const uint SwpShowWindow = 0x0040;

    private static readonly IntPtr HwndTopMost = new IntPtr(-1);
    private static readonly IntPtr HwndNoTopMost = new IntPtr(-2);

    private IntPtr windowHandle;
    private bool isClickThrough;
    private bool isTopMost;

    public bool IsClickThrough => isClickThrough;

    public void Initialize()
    {
        Application.runInBackground = true;

        #if !UNITY_EDITOR && UNITY_STANDALONE_WIN
        Screen.fullScreenMode = FullScreenMode.FullScreenWindow;
        Screen.SetResolution(Display.main.systemWidth, Display.main.systemHeight, FullScreenMode.FullScreenWindow);
        windowHandle = GetActiveWindow();
        ApplyTransparentFrame();
        SetTopMost(true);
        SetClickThrough(false);
        #endif
    }

    public void SetTopMost(bool enabled)
    {
        isTopMost = enabled;

        #if !UNITY_EDITOR && UNITY_STANDALONE_WIN
        if (windowHandle == IntPtr.Zero)
        {
            windowHandle = GetActiveWindow();
        }

        SetWindowPos(
            windowHandle,
            enabled ? HwndTopMost : HwndNoTopMost,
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
            windowHandle = GetActiveWindow();
        }

        var style = GetWindowLongPtr(windowHandle, GwlExStyle).ToInt64();
        style |= WsExLayered;

        if (enabled)
        {
            style |= WsExTransparent;
        }
        else
        {
            style &= ~WsExTransparent;
        }

        SetWindowLongPtr(windowHandle, GwlExStyle, new IntPtr(style));
        SetLayeredWindowAttributes(windowHandle, 0, 255, LwaAlpha);
        #endif
    }

    public bool IsHotkeyPressed()
    {
        #if UNITY_STANDALONE_WIN || UNITY_EDITOR_WIN
        bool ctrl = (GetAsyncKeyState(0x11) & 0x8000) != 0;
        bool alt = (GetAsyncKeyState(0x12) & 0x8000) != 0;
        bool o = (GetAsyncKeyState(0x4F) & 0x8000) != 0;
        return ctrl && alt && o;
        #else
        return false;
        #endif
    }

    private void ApplyTransparentFrame()
    {
        #if !UNITY_EDITOR && UNITY_STANDALONE_WIN
        var margins = new Margins { Left = -1, Right = -1, Top = -1, Bottom = -1 };
        DwmExtendFrameIntoClientArea(windowHandle, ref margins);
        var style = GetWindowLongPtr(windowHandle, GwlExStyle).ToInt64() | WsExLayered;
        SetWindowLongPtr(windowHandle, GwlExStyle, new IntPtr(style));
        SetLayeredWindowAttributes(windowHandle, 0, 255, LwaAlpha);
        #endif
    }

    #if UNITY_STANDALONE_WIN || UNITY_EDITOR_WIN
    [StructLayout(LayoutKind.Sequential)]
    private struct Margins
    {
        public int Left;
        public int Right;
        public int Top;
        public int Bottom;
    }

    [DllImport("user32.dll")]
    private static extern IntPtr GetActiveWindow();

    [DllImport("user32.dll")]
    private static extern bool SetWindowPos(IntPtr hWnd, IntPtr hWndInsertAfter, int x, int y, int cx, int cy, uint flags);

    [DllImport("user32.dll")]
    private static extern bool SetLayeredWindowAttributes(IntPtr hwnd, uint crKey, byte bAlpha, uint dwFlags);

    [DllImport("dwmapi.dll")]
    private static extern int DwmExtendFrameIntoClientArea(IntPtr hwnd, ref Margins margins);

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
