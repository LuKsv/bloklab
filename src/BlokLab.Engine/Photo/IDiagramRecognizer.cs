namespace BlokLab.Engine.Photo;

/// <summary>Reads a block diagram from a picture and answers with BlokScript text. Implementations hide the provider (D18).</summary>
public interface IDiagramRecognizer
{
    /// <summary>The raw text of the answer (it may be wrapped in a code fence; <see cref="PhotoRecognition"/> cleans it).</summary>
    /// <exception cref="RecognitionException">The provider refused or could not be reached.</exception>
    /// <exception cref="OperationCanceledException">The user cancelled.</exception>
    Task<string> RecognizeAsync(RecognitionRequest request, CancellationToken cancellation);
}
