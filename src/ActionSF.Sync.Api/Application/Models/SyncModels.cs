namespace ActionSF.Sync.Api.Application.Models;

public sealed class SyncQueryParameters
{
    public required string VendedorId { get; init; }
    public required string SupervisorId { get; init; }
    public bool ComEstoque { get; init; } = true;
    public bool ExibirEstoque { get; init; } = true;
    public bool PrecoOferta { get; init; } = true;
    public bool AplicarControleVfe { get; init; }
    public long? ControleVfeId { get; init; }
    public int Page { get; init; } = 1;
    public int PageSize { get; init; } = 1000;
}

public enum SyncEntityType
{
    Produtos,
    Estoques,
    PrecosRegiao
}

public sealed class AuthenticatedUserContext
{
    public required string Usuario { get; init; }
    public required string VendedorId { get; init; }
    public required string SupervisorId { get; init; }
    public string? DeviceId { get; init; }
}
