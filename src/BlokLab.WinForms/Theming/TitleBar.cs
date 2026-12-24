// Biblioteka wywołań systemu Windows.
using System.Runtime.InteropServices;

// Przestrzeń nazw motywów.
namespace BlokLab.WinForms.Theming;

/// <summary>Dark or light window title bar (Windows 10 20H1 and newer); elsewhere it does nothing.</summary>
// Ciemny pasek tytułu okna (Windows 10/11; klasa statyczna częściowa).
internal static partial class TitleBar
{
    // Stałe systemu Windows.
    private const int DwmUseImmersiveDarkMode = 20;
    private const int WmNcActivate = 0x0086;

    // Czy system to obsługuje.
    private static bool Supported => OperatingSystem.IsWindowsVersionAtLeast(10, 0, 19041);

    // Ustawia ciemny albo jasny pasek tytułu.
    public static void SetDark(Form form, bool dark)
    {
        // Brak uchwytu albo nieobsługiwane…
        if (!form.IsHandleCreated || !Supported)
        {
            // …koniec.
            return;
        }

        // Wartość.
        int value = dark ? 1 : 0;
        // Ustawiono…
        if (DwmSetWindowAttribute(form.Handle, DwmUseImmersiveDarkMode, ref value, sizeof(int)) == 0)
        {
            // Windows 10 repaints the title bar only when its active state changes; Windows 11 does it at once.
            bool active = Form.ActiveForm == form;
            // …przerysowanie…
            _ = SendMessage(form.Handle, WmNcActivate, active ? 0 : 1, IntPtr.Zero);
            // …(dwa razy).
            _ = SendMessage(form.Handle, WmNcActivate, active ? 1 : 0, IntPtr.Zero);
        }
    }

    /// <summary>Whether the title bar of <paramref name="form"/> is dark now; <see langword="null"/> when Windows cannot tell.</summary>
    // Czy pasek ciemny (albo null).
    public static bool? IsDark(Form form)
    {
        // Brak uchwytu albo nieobsługiwane…
        if (!form.IsHandleCreated || !Supported)
        {
            // …null.
            return null;
        }

        // Odczyt.
        return DwmGetWindowAttribute(form.Handle, DwmUseImmersiveDarkMode, out int value, sizeof(int)) == 0 ? value != 0 : null;
    }

    // Atrybut: funkcja z biblioteki dwmapi (ustawianie).
    [LibraryImport("dwmapi.dll")]
    private static partial int DwmSetWindowAttribute(IntPtr hwnd, int attribute, ref int value, int size);

    // Atrybut: funkcja z biblioteki dwmapi (odczyt).
    [LibraryImport("dwmapi.dll")]
    private static partial int DwmGetWindowAttribute(IntPtr hwnd, int attribute, out int value, int size);

    // Atrybut: funkcja z biblioteki user32 (wiadomość).
    [LibraryImport("user32.dll", EntryPoint = "SendMessageW")]
    private static partial IntPtr SendMessage(IntPtr hwnd, int message, nint wParam, IntPtr lParam);
}
