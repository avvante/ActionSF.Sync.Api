using ActionSF.Sync.Api.Application.DTOs;
using ActionSF.Sync.Api.Application.Models;
using ActionSF.Sync.Api.Configuration;
using ActionSF.Sync.Api.Infrastructure.Oracle;
using Microsoft.Extensions.Options;

namespace ActionSF.Sync.Api.Application.Services;

public interface ISyncService
{
    Task<PagedResponseDto<ProdutoDto>> GetProdutosAsync(SyncQueryParameters parameters, string requestId, CancellationToken cancellationToken);
    Task<PagedResponseDto<EstoqueDto>> GetEstoquesAsync(SyncQueryParameters parameters, string requestId, CancellationToken cancellationToken);
    Task<PagedResponseDto<PrecoRegiaoDto>> GetPrecosRegiaoAsync(SyncQueryParameters parameters, string requestId, CancellationToken cancellationToken);
    Task<PagedResponseDto<object>> GetAtualizacaoParcialAsync(AtualizacaoParcialRequestDto request, string requestId, CancellationToken cancellationToken);
}

public sealed class SyncService : ISyncService
{
    private readonly ISyncRepository _repository;
    private readonly SyncOptions _syncOptions;

    public SyncService(ISyncRepository repository, IOptions<SyncOptions> syncOptions)
    {
        _repository = repository;
        _syncOptions = syncOptions.Value;
    }

    public async Task<PagedResponseDto<ProdutoDto>> GetProdutosAsync(SyncQueryParameters parameters, string requestId, CancellationToken cancellationToken)
    {
        var normalized = Normalize(parameters);
        var (items, total) = await _repository.GetProdutosAsync(normalized, cancellationToken);
        return BuildPagedResponse("produtos", normalized.Page, normalized.PageSize, total, items, requestId);
    }

    public async Task<PagedResponseDto<EstoqueDto>> GetEstoquesAsync(SyncQueryParameters parameters, string requestId, CancellationToken cancellationToken)
    {
        var normalized = Normalize(parameters);
        var (items, total) = await _repository.GetEstoquesAsync(normalized, cancellationToken);
        return BuildPagedResponse("estoques", normalized.Page, normalized.PageSize, total, items, requestId);
    }

    public async Task<PagedResponseDto<PrecoRegiaoDto>> GetPrecosRegiaoAsync(SyncQueryParameters parameters, string requestId, CancellationToken cancellationToken)
    {
        var normalized = Normalize(parameters);
        var (items, total) = await _repository.GetPrecosRegiaoAsync(normalized, cancellationToken);
        return BuildPagedResponse("precosRegiao", normalized.Page, normalized.PageSize, total, items, requestId);
    }

    public async Task<PagedResponseDto<object>> GetAtualizacaoParcialAsync(AtualizacaoParcialRequestDto request, string requestId, CancellationToken cancellationToken)
    {
        var entity = ResolveEntity(request);
        var parameters = new SyncQueryParameters
        {
            VendedorId = request.VendedorId,
            SupervisorId = request.SupervisorId,
            ComEstoque = request.ComEstoque,
            ExibirEstoque = request.ExibirEstoque,
            PrecoOferta = request.PrecoOferta,
            AplicarControleVfe = request.AplicarControleVfe,
            ControleVfeId = request.ControleVfeId,
            Page = request.Page,
            PageSize = request.PageSize
        };

        return entity switch
        {
            SyncEntityType.Produtos => await MapObjectPage(await GetProdutosAsync(parameters, requestId, cancellationToken)),
            SyncEntityType.Estoques => await MapObjectPage(await GetEstoquesAsync(parameters, requestId, cancellationToken)),
            SyncEntityType.PrecosRegiao => await MapObjectPage(await GetPrecosRegiaoAsync(parameters, requestId, cancellationToken)),
            _ => throw new ArgumentException("Entidade de sincronização inválida.")
        };
    }

    private SyncQueryParameters Normalize(SyncQueryParameters parameters)
    {
        return new SyncQueryParameters
        {
            VendedorId = parameters.VendedorId,
            SupervisorId = parameters.SupervisorId,
            ComEstoque = parameters.ComEstoque,
            ExibirEstoque = parameters.ExibirEstoque,
            PrecoOferta = parameters.PrecoOferta,
            AplicarControleVfe = parameters.AplicarControleVfe,
            ControleVfeId = parameters.ControleVfeId,
            Page = Math.Max(1, parameters.Page),
            PageSize = Math.Clamp(parameters.PageSize <= 0 ? _syncOptions.DefaultPageSize : parameters.PageSize, 1, _syncOptions.MaxPageSize)
        };
    }

    private static SyncEntityType ResolveEntity(AtualizacaoParcialRequestDto request)
    {
        var entity = request.EntidadeAtual;
        if (string.IsNullOrWhiteSpace(entity) && request.Entidades.Count > 0)
            entity = request.Entidades[0];

        return entity?.Trim().ToLowerInvariant() switch
        {
            "produtos" => SyncEntityType.Produtos,
            "estoques" => SyncEntityType.Estoques,
            "precosregiao" or "precos-regiao" or "precos_regiao" => SyncEntityType.PrecosRegiao,
            _ => throw new ArgumentException("Informe uma entidade válida: produtos, estoques ou precosRegiao.")
        };
    }

    private static PagedResponseDto<T> BuildPagedResponse<T>(string entity, int page, int pageSize, long total, IReadOnlyList<T> data, string requestId)
    {
        var totalPages = pageSize == 0 ? 0 : (int)Math.Ceiling(total / (double)pageSize);
        return new PagedResponseDto<T>
        {
            Success = true,
            Entity = entity,
            GeneratedAt = DateTimeOffset.Now.ToString("o"),
            RequestId = requestId,
            Page = page,
            PageSize = pageSize,
            TotalItems = total,
            TotalPages = totalPages,
            HasNextPage = page < totalPages,
            NextPage = page < totalPages ? page + 1 : null,
            Data = data
        };
    }

    private static Task<PagedResponseDto<object>> MapObjectPage<T>(PagedResponseDto<T> source)
    {
        return Task.FromResult(new PagedResponseDto<object>
        {
            Success = source.Success,
            Entity = source.Entity,
            ApiVersion = source.ApiVersion,
            SchemaVersion = source.SchemaVersion,
            GeneratedAt = source.GeneratedAt,
            RequestId = source.RequestId,
            Page = source.Page,
            PageSize = source.PageSize,
            TotalItems = source.TotalItems,
            TotalPages = source.TotalPages,
            HasNextPage = source.HasNextPage,
            NextPage = source.NextPage,
            SyncToken = source.SyncToken,
            Data = source.Data.Cast<object>().ToList(),
            Errors = source.Errors
        });
    }
}
