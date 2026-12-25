// Przestrzeń nazw rozpoznawania zdjęć.
namespace BlokLab.Engine.Photo;

/// <summary>The recognition could not be done; the message is in Polish and says what to do (a wrong key, no network, a limit, a bad answer).</summary>
// Błąd rozpoznawania z komunikatem dla użytkownika (dziedziczy po Exception).
public sealed class RecognitionException : Exception
{
    /// <summary>An exception with the message for the user.</summary>
    // Błąd z komunikatem.
    public RecognitionException(string message)
        : base(message)
    {
    }

    /// <summary>An exception with the message for the user and its cause.</summary>
    // Błąd z komunikatem i przyczyną.
    public RecognitionException(string message, Exception inner)
        : base(message, inner)
    {
    }
}
