/* VBWR B
 * Project: MarkVibe | Creator: Umberto Giacobbi
 * Created with AI: OpenAI Codex; native Mica for the workspace chrome
 * Modified with AI: OpenAI Codex; user-selectable window materials and alpha composition
 * Human guidance: use Mica in the shell and Acrylic for raised controls
 * Copyright (c) 2026 Umberto Giacobbi | License: MIT (see LICENSE)
 * VBWR E */
using System.Runtime.InteropServices;
using MarkVibe.Core;
using Microsoft.UI;
using Microsoft.UI.Composition;
using Microsoft.UI.Composition.SystemBackdrops;
using Microsoft.UI.Xaml;
using Microsoft.UI.Xaml.Media;
using Windows.UI.ViewManagement;
using SystemColorBrush = global::Windows.UI.Composition.CompositionColorBrush;
using SystemCompositor = global::Windows.UI.Composition.Compositor;

namespace MarkVibe.Windows;

/// <summary>Creates the material behind the workspace controls.</summary>
internal static class WindowsWorkspaceBackdrop
{
    /// <summary>Resolves the saved material ID, using standard Mica for the theme default.</summary>
    internal static SystemBackdrop Create(string material) => material switch
    {
        WindowBackground.NoMaterial => new ClearWorkspaceBackdrop(),
        WindowBackground.AcrylicMaterial => new DesktopAcrylicBackdrop(),
        _ => new MicaBackdrop { Kind = MicaKind.Base }
    };
}

/// <summary>Lets the desktop show through areas without an app background while keeping foreground input and rendering native.</summary>
internal sealed partial class ClearWorkspaceBackdrop : SystemBackdrop
{
    private const uint EraseBackground = 0x0014;
    private const uint CompositionChanged = 0x031E;
    private const uint SettingChanged = 0x001A;
    private const uint BlurBehindEnable = 1;
    private const uint BlurBehindRegion = 2;
    private const uint InvalidateAndErase = 0x0005;
    private const int BlackBrush = 4;
    private const nuint SubclassId = 1;

    private readonly UISettings _settings = new();
    private SubclassProcedure? _procedure;
    private nint _window;
    private SystemCompositor? _compositor;
    private SystemColorBrush? _brush;
    private bool _alphaEnabled;

    /// <summary>Attaches a compositor brush and enables alpha on the underlying top-level Win32 surface.</summary>
    protected override void OnTargetConnected(ICompositionSupportsSystemBackdrop target, XamlRoot root)
    {
        base.OnTargetConnected(target, root);
        _window = Win32Interop.GetWindowFromWindowId(root.ContentIslandEnvironment.AppWindowId);
        DispatcherQueue.EnsureSystemDispatcherQueue();
        _compositor = new SystemCompositor();
        _brush = _compositor.CreateColorBrush(_settings.GetColorValue(UIColorType.Background));
        target.SystemBackdrop = _brush;

        SubclassProcedure procedure = HandleWindowMessage;
        if (_window != 0 && SetWindowSubclass(_window, procedure, SubclassId, 0))
        {
            _procedure = procedure;
            UpdateCompositing();
        }
    }

    /// <summary>Detaches the native callback and restores standard window painting before the next material takes over.</summary>
    protected override void OnTargetDisconnected(ICompositionSupportsSystemBackdrop target)
    {
        if (_procedure is { } procedure)
        {
            RemoveWindowSubclass(_window, procedure, SubclassId);
            _procedure = null;
            if (_alphaEnabled)
            {
                var disabled = new BlurBehind { Flags = BlurBehindEnable };
                DwmEnableBlurBehindWindow(_window, in disabled);
                RedrawWindow(_window, 0, 0, InvalidateAndErase);
                _alphaEnabled = false;
            }
        }
        _window = 0;
        if (_brush is { } brush)
        {
            target.SystemBackdrop = null;
            brush.Dispose();
            _brush = null;
        }
        _compositor?.Dispose();
        _compositor = null;
        base.OnTargetDisconnected(target);
    }

    /// <summary>Reapplies desktop composition or uses the system background when transparency effects are off.</summary>
    private void UpdateCompositing()
    {
        if (_settings.AdvancedEffectsEnabled)
        {
            // DWM honors client alpha through this API on modern Windows. An off-client region keeps
            // the background unblurred. Use a clear brush in the XAML composition layer as well.
            var region = CreateRectRgn(-2, -2, -1, -1);
            if (region != 0)
            {
                try
                {
                    var margins = default(FrameMargins);
                    DwmExtendFrameIntoClientArea(_window, in margins);
                    var setup = new BlurBehind { Flags = BlurBehindEnable | BlurBehindRegion, Enabled = 1, Region = region };
                    _alphaEnabled = DwmEnableBlurBehindWindow(_window, in setup) >= 0;
                }
                finally
                {
                    DeleteObject(region);
                }
            }
        }
        else if (_alphaEnabled)
        {
            var disabled = new BlurBehind { Flags = BlurBehindEnable };
            DwmEnableBlurBehindWindow(_window, in disabled);
            _alphaEnabled = false;
        }

        if (_brush is { } brush)
        {
            brush.Color = _alphaEnabled ? Colors.Transparent : _settings.GetColorValue(UIColorType.Background);
        }
        RedrawWindow(_window, 0, 0, InvalidateAndErase);
    }

    /// <summary>Clears the Win32 backing store to zero alpha and leaves other messages in the normal chain.</summary>
    private nint HandleWindowMessage(nint window, uint message, nint wParam, nint lParam, nuint subclassId, nuint data)
    {
        if (message == EraseBackground && _alphaEnabled && GetClientRect(window, out var client))
        {
            if (FillRect(wParam, in client, GetStockObject(BlackBrush)) != 0)
            {
                return 1;
            }
        }
        else if (message is CompositionChanged or SettingChanged)
        {
            UpdateCompositing();
        }
        return DefSubclassProc(window, message, wParam, lParam);
    }

    /// <summary>Defines the native per-window message callback.</summary>
    private delegate nint SubclassProcedure(nint window, uint message, nint wParam, nint lParam, nuint subclassId, nuint data);

    /// <summary>Describes the four DWM frame insets in physical pixels.</summary>
    [StructLayout(LayoutKind.Sequential)]
    private struct FrameMargins
    {
        public int Left;
        public int Right;
        public int Top;
        public int Bottom;
    }

    /// <summary>Describes which DWM composition settings are being applied to the client area.</summary>
    [StructLayout(LayoutKind.Sequential)]
    private struct BlurBehind
    {
        public uint Flags;
        public int Enabled;
        public nint Region;
        public int TransitionOnMaximized;
    }

    /// <summary>Holds a native window rectangle in physical pixels.</summary>
    [StructLayout(LayoutKind.Sequential)]
    private struct NativeRect
    {
        public int Left;
        public int Top;
        public int Right;
        public int Bottom;
    }

    /// <summary>Attaches a callback on the window's owning UI thread.</summary>
    [DllImport("comctl32.dll", ExactSpelling = true)]
    [return: MarshalAs(UnmanagedType.Bool)]
    private static extern bool SetWindowSubclass(nint window, SubclassProcedure procedure, nuint subclassId, nuint data);

    /// <summary>Removes the callback with the same identity used to attach it.</summary>
    [DllImport("comctl32.dll", ExactSpelling = true)]
    [return: MarshalAs(UnmanagedType.Bool)]
    private static extern bool RemoveWindowSubclass(nint window, SubclassProcedure procedure, nuint subclassId);

    /// <summary>Forwards a message to the next subclass or the window procedure.</summary>
    [DllImport("comctl32.dll", ExactSpelling = true)]
    private static extern nint DefSubclassProc(nint window, uint message, nint wParam, nint lParam);

    /// <summary>Sets DWM alpha composition for a top-level Win32 window.</summary>
    [DllImport("dwmapi.dll", ExactSpelling = true)]
    private static extern int DwmEnableBlurBehindWindow(nint window, in BlurBehind settings);

    /// <summary>Updates frame insets before enabling independent client alpha.</summary>
    [DllImport("dwmapi.dll", ExactSpelling = true)]
    private static extern int DwmExtendFrameIntoClientArea(nint window, in FrameMargins margins);

    /// <summary>Creates a caller-owned region used to configure the DWM backdrop.</summary>
    [DllImport("gdi32.dll", ExactSpelling = true)]
    private static extern nint CreateRectRgn(int left, int top, int right, int bottom);

    /// <summary>Releases the caller-owned region after DWM has read it.</summary>
    [DllImport("gdi32.dll", ExactSpelling = true)]
    [return: MarshalAs(UnmanagedType.Bool)]
    private static extern bool DeleteObject(nint handle);

    /// <summary>Returns a shared system brush for clearing the native background.</summary>
    [DllImport("gdi32.dll", ExactSpelling = true)]
    private static extern nint GetStockObject(int index);

    /// <summary>Gets the bounds of the client area to erase.</summary>
    [DllImport("user32.dll", ExactSpelling = true)]
    [return: MarshalAs(UnmanagedType.Bool)]
    private static extern bool GetClientRect(nint window, out NativeRect rect);

    /// <summary>Erases the native background in the supplied paint context.</summary>
    [DllImport("user32.dll", ExactSpelling = true)]
    private static extern int FillRect(nint dc, in NativeRect rect, nint brush);

    /// <summary>Invalidates the client area after a compositing change.</summary>
    [DllImport("user32.dll", ExactSpelling = true)]
    [return: MarshalAs(UnmanagedType.Bool)]
    private static extern bool RedrawWindow(nint window, nint rect, nint region, uint flags);
}
