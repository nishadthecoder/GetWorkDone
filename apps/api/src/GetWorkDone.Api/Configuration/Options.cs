using System.ComponentModel.DataAnnotations;

namespace GetWorkDone.Api.Configuration;

/// <summary>
/// Strongly-typed, validated configuration. Bound at startup with
/// <c>ValidateDataAnnotations</c> + <c>ValidateOnStart</c> so a misconfigured
/// deployment fails fast instead of at first request.
/// </summary>
public sealed class DatabaseOptions
{
    public const string SectionName = "Database";

    /// <summary>Npgsql connection string. Supplied via environment or secret store.</summary>
    [Required(AllowEmptyStrings = false)]
    public string ConnectionString { get; init; } = string.Empty;

    /// <summary>Command timeout in seconds.</summary>
    [Range(1, 300)]
    public int CommandTimeoutSeconds { get; init; } = 30;
}

public sealed class RedisOptions
{
    public const string SectionName = "Redis";

    [Required(AllowEmptyStrings = false)]
    public string ConnectionString { get; init; } = string.Empty;

    /// <summary>Key prefix so multiple environments can share one instance safely.</summary>
    [Required(AllowEmptyStrings = false)]
    public string InstanceName { get; init; } = "gwd:";
}

public sealed class JwtOptions
{
    public const string SectionName = "Auth:Jwt";

    [Required(AllowEmptyStrings = false)]
    public string Issuer { get; init; } = string.Empty;

    [Required(AllowEmptyStrings = false)]
    public string Audience { get; init; } = string.Empty;

    /// <summary>
    /// Signing key. Never commit a value; supply via user-secrets or the
    /// platform secret store. Minimum length enforced.
    /// </summary>
    [Required(AllowEmptyStrings = false)]
    [MinLength(32, ErrorMessage = "JWT signing key must be at least 32 characters.")]
    public string SigningKey { get; init; } = string.Empty;

    [Range(1, 1440)]
    public int AccessTokenMinutes { get; init; } = 15;

    [Range(1, 90)]
    public int RefreshTokenDays { get; init; } = 30;
}
