using BlokLab.Engine.Diagrams.Script;

namespace BlokLab.Engine.Tests.Diagrams.Script;

public class BlokScriptDiagnosticsTests
{
    [Theory]
    [InlineData("wyjścia: Y", "Linia 1, kolumna 1: Brak deklaracji „wejścia:”. Dodaj np. „wejścia: U”.")]
    [InlineData("wejścia: U", "Linia 1, kolumna 1: Brak deklaracji „wyjścia:”. Dodaj np. „wyjścia: Y”.")]
    [InlineData("wejścia: Gp", "Linia 1, kolumna 10: Nazwa „Gp” jest niepoprawna: po literze mogą stać tylko cyfry. Indeks oddziel podkreśleniem, np. G_p.")]
    [InlineData("wejścia: U, U", "Linia 1, kolumna 13: Nazwa „U” została zadeklarowana więcej niż raz.")]
    [InlineData("wejścia: U\ninputs: Z", "Linia 2, kolumna 1: Deklarację „inputs:” można podać tylko raz.")]
    [InlineData("outputs Y", "Linia 1, kolumna 1: Po słowie „outputs” brakuje dwukropka.")]
    [InlineData("wejścia:", "Linia 1, kolumna 1: Po deklaracji „wejścia:” wpisz co najmniej jedną nazwę.")]
    [InlineData("wejścia: U\nwyjścia: Y\nY -> G1", "Linia 3, kolumna 1: Y jest wyjściem, więc nie może wysyłać sygnału dalej.")]
    [InlineData("wejścia: U\nwyjścia: Y\nG1 -> U", "Linia 3, kolumna 7: Wejście U nie może być celem połączenia.")]
    [InlineData("wejścia: U\nwyjścia: Y\nU -> −G1", "Linia 3, kolumna 7: Znak „−” można podać tylko przy sumatorze, a G1 jest innym elementem.")]
    [InlineData("wejścia: U, Z\nwyjścia: Y\nU -> G1 -> Y\nZ -> G1", "Linia 4, kolumna 6: blok G1 ma już sygnał wejściowy (z linii 3). Rozgałęź sygnał węzłem P albo użyj sumatora.")]
    [InlineData("wejścia: U\nwyjścia: Y\nU -> G1 -> Y\noczekiwane Q/U = G1", "Linia 4, kolumna 12: Q nie jest zadeklarowanym wyjściem.")]
    [InlineData("wejścia: U\nwyjścia: Y\nU -> G1 -> Y\noczekiwane Y/Q = G1", "Linia 4, kolumna 14: Q nie jest zadeklarowanym wejściem.")]
    [InlineData("oczekiwane Y = G1", "Linia 1, kolumna 1: Oczekiwany zapis wyniku to „oczekiwane Y/U = wyrażenie”.")]
    [InlineData("wejścia: U\nwyjścia: Y\nU -> G1 -> Y\nG1 =", "Linia 4, kolumna 4: Po znaku „=” wpisz wartość bloku albo parametru.")]
    [InlineData("wejścia: U\nwyjścia: Y\nU -> G1 ->", "Linia 3, kolumna 9: W łańcuchu połączeń brakuje elementu po strzałce.")]
    [InlineData("wejścia: U\nwyjścia: Y\nU -> G1 -> Y\nG1 = s^1.5", "Linia 4, kolumna 8: Wykładnik musi być liczbą całkowitą, a nie „1.5”. Ułamkowe potęgi nie są obsługiwane.")]
    [InlineData("wejścia: U\nwyjścia: Y\nU -> G1 -> Y\nG1 = 1/0", "Linia 4, kolumna 6: Wartość zawiera dzielenie przez zero. Zmień mianownik wyrażenia.")]
    [InlineData("wejścia: U\nwyjścia: Y\nU -> [1/(s+1] -> Y", "Linia 3, kolumna 6: brakuje zamykającego nawiasu kwadratowego „]” dla wartości bloku.")]
    public void ParseWithDiagnostics_ReturnsExactPolishMessage(string source, string expectedMessage)
    {
        BlokScriptParseResult result = BlokScriptParser.ParseWithDiagnostics(source);

        Assert.False(result.IsSuccess);
        Assert.Equal(expectedMessage, result.Errors[0].Message);
    }

    [Fact]
    public void ParseWithDiagnostics_CollectsErrorsFromSeparateStatements()
    {
        BlokScriptParseResult result = BlokScriptParser.ParseWithDiagnostics("wejścia: Gp\noutputs Y\nU -> [1/(s+1]");

        Assert.False(result.IsSuccess);
        Assert.Contains(result.Errors, error => error.Line == 1 && error.Message.Contains("Gp", StringComparison.Ordinal));
        Assert.Contains(result.Errors, error => error.Line == 2 && error.Message.Contains("dwukropka", StringComparison.Ordinal));
        Assert.Contains(result.Errors, error => error.Line == 3 && error.Message.Contains("nawiasu kwadratowego", StringComparison.Ordinal));
    }

    [Fact]
    public void Parse_ThrowsAllCollectedMessagesTogether()
    {
        FormatException exception = Assert.Throws<FormatException>(() => BlokScriptParser.Parse("outputs Y\nwejścia: U"));

        Assert.Contains("Linia 1, kolumna 1: Po słowie „outputs” brakuje dwukropka.", exception.Message);
    }
}
