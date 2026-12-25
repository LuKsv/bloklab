// Biblioteki: kodowanie tekstu i narzędzie.
using System.Text;
using BlokLab.Cli;

// Polskie znaki w konsoli.
Console.OutputEncoding = Encoding.UTF8;
// Uruchamiamy narzędzie i zwracamy kod wyjścia.
return CliApp.Run(args, Console.Out, Console.Error);
