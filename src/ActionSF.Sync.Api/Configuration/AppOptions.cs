namespace ActionSF.Sync.Api.Configuration;

public sealed class OracleOptions
{
    public const string SectionName = "Oracle";

    public string ConnectionString { get; set; } = string.Empty;
    public int CommandTimeoutSeconds { get; set; } = 120;
}

public sealed class SyncOptions
{
    public const string SectionName = "Sync";

    public int DefaultPageSize { get; set; } = 1000;
    public int MaxPageSize { get; set; } = 1000;
}

public sealed class JwtOptions
{
    public const string SectionName = "Jwt";

    public string Issuer { get; set; } = "ActionSF.Sync.Api";
    public string Audience { get; set; } = "ActionSF.Mobile";
    public string SigningKey { get; set; } = string.Empty;
    public int ExpirationMinutes { get; set; } = 60;
}

public sealed class AuthOptions
{
    public const string SectionName = "Auth";

    /// <summary>
    /// Quando true, valida usuário/senha no Oracle. Quando false, usa usuários de desenvolvimento.
    /// </summary>
    public bool ValidateAgainstOracle { get; set; } = true;
}
