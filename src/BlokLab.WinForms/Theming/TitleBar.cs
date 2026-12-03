using System.Runtime.InteropServices;

namespace BlokLab.WinForms.Theming;

/// <summary>Dark or light window title bar (Windows 10 20H1 and newer); elsewhere it does nothing.</summary>
internal static partial class TitleBar
{
    private const int DwmUseImmersiveDarkMode = 20;
    private const int WmNcActivate = 0x0086;

    private static bool Supported => OperatingSystem.IsWindowsVersionAtLeast(10, 0, 19041);

    public static void SetDark(Form form, bool dark)
    {
        if (!form.IsHandleCreated || !Supported)
        {
            return;
        }

        int value = dark ? 1 : 0;
        if (DwmSetWindowAttribute(form.Handle, DwmUseImmersiveDarkMode, ref value, sizeof(int)) == 0)
        {
            // Windows 10 repaints the title bar only when its active state changes; Windows 11 does it at once.
            bool active = Form.ActiveForm == form;
            _ = SendMessage(form.Handle, WmNcActivate, active ? 0 : 1, IntPtr.Zero);
            _ = SendMessage(form.Handle, WmNcActivate, active ? 1 : 0, IntPtr.Zero);
        }
    }

    /// <summary>Whether the title bar of <paramref name="form"/> is dark now; <see langword="null"/> when Windows cannot tell.</summary>
    public static bool? IsDark(Form form)
    {
        if (!form.IsHandleCreated || !Supported)
        {
            return null;
        }

        return DwmGetWindowAttribute(form.Handle, DwmUseImmersiveDarkMode, out int value, sizeof(int)) == 0 ? value != 0 : null;
    }

    [LibraryImport("dwmapi.dll")]
    private static partial int DwmSetWindowAttribute(IntPtr hwnd, int attribute, ref int value, int size);

    [LibraryImport("dwmapi.dll")]
    private static partial int DwmGetWindowAttribute(IntPtr hwnd, int attribute, out int value, int size);

    [LibraryImport("user32.dll", EntryPoint = "SendMessageW")]
    private static partial IntPtr SendMessage(IntPtr hwnd, int message, nint wParam, IntPtr lParam);
}
