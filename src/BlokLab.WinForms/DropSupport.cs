// Przestrzeń nazw aplikacji Windows Forms.
namespace BlokLab.WinForms;

/// <summary>
/// Whether a window may accept dropped files: Windows registers a drop target through OLE, which works only on a single-threaded
/// (STA) thread. The program runs on one (<c>[STAThread]</c>); on another thread (the tests of xUnit run on MTA threads) the
/// registration takes seconds and can hang the thread, so there a window does not accept drops at all.
/// </summary>
// Czy przeciąganie plików do okna jest dostępne.
public static class DropSupport
{
    /// <summary>True on an STA thread, where <see cref="Control.AllowDrop"/> may be switched on.</summary>
    // Tylko w wątku STA (wymaganie Windows dla przeciągania).
    public static bool Available => Thread.CurrentThread.GetApartmentState() == ApartmentState.STA;
}
