namespace BlokLab.Engine.Photo;

/// <summary>The recognition could not be done; the message is in Polish and says what to do (a wrong key, no network, a limit, a bad answer).</summary>
public sealed class RecognitionException : Exception
{
    /// <summary>An exception with the message for the user.</summary>
    public RecognitionException(string message)
        : base(message)
    {
    }

    /// <summary>An exception with the message for the user and its cause.</summary>
    public RecognitionException(string message, Exception inner)
        : base(message, inner)
    {
    }
}
