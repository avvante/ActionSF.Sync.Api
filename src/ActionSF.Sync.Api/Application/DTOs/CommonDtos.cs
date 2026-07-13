namespace ActionSF.Sync.Api.Application.DTOs;

public sealed class ApiErrorDto
{
    public string Code { get; set; } = string.Empty;
    public string Message { get; set; } = string.Empty;
    public string? Detail { get; set; }
}

public sealed class PagedResponseDto<T>
{
    public bool Success { get; set; } = true;
    public string Entity { get; set; } = string.Empty;
    public string ApiVersion { get; set; } = "1.0";
    public string SchemaVersion { get; set; } = "1.0";
    public string GeneratedAt { get; set; } = string.Empty;
    public string RequestId { get; set; } = string.Empty;
    public int Page { get; set; }
    public int PageSize { get; set; }
    public long TotalItems { get; set; }
    public int TotalPages { get; set; }
    public bool HasNextPage { get; set; }
    public int? NextPage { get; set; }
    public string? SyncToken { get; set; }
    public IReadOnlyList<T> Data { get; set; } = Array.Empty<T>();
    public IReadOnlyList<ApiErrorDto> Errors { get; set; } = Array.Empty<ApiErrorDto>();
}

public sealed class AtualizacaoParcialRequestDto
{
    public string VendedorId { get; set; } = string.Empty;
    public string SupervisorId { get; set; } = string.Empty;
    public bool ComEstoque { get; set; } = true;
    public bool ExibirEstoque { get; set; } = true;
    public bool PrecoOferta { get; set; } = true;
    public bool AplicarControleVfe { get; set; }
    public long? ControleVfeId { get; set; }
    public IReadOnlyList<string> Entidades { get; set; } = Array.Empty<string>();
    public int Page { get; set; } = 1;
    public int PageSize { get; set; } = 1000;
    public string? EntidadeAtual { get; set; }
}

public sealed class LoginRequestDto
{
    public string Usuario { get; set; } = string.Empty;
    public string Senha { get; set; } = string.Empty;
    public string? DeviceId { get; set; }
    public string? AppVersion { get; set; }
}

public sealed class LoginResponseDto
{
    public string AccessToken { get; set; } = string.Empty;
    public string TokenType { get; set; } = "Bearer";
    public int ExpiresIn { get; set; }
    public string VendedorId { get; set; } = string.Empty;
    public string SupervisorId { get; set; } = string.Empty;
}
