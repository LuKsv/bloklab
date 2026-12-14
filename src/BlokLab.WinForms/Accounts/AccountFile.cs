using System.Text.Json.Serialization;

namespace BlokLab.WinForms.Accounts;

/// <summary>The content of <c>accounts.json</c>.</summary>
/// <param name="Accounts">All accounts of this computer.</param>
/// <param name="LastLogin">The login used last, offered again in the login window.</param>
/// <param name="RememberLogin">Whether the login window offers the last login again (the "Zapamiętaj login" box).</param>
public sealed record AccountFile(List<AccountRecord> Accounts, string? LastLogin, bool RememberLogin = true);

/// <summary>JSON of <see cref="AccountFile"/> (System.Text.Json source generator).</summary>
[JsonSourceGenerationOptions(WriteIndented = true)]
[JsonSerializable(typeof(AccountFile))]
internal sealed partial class AccountJson : JsonSerializerContext;
