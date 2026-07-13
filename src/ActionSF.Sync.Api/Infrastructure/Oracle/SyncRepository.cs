using ActionSF.Sync.Api.Application.DTOs;
using ActionSF.Sync.Api.Application.Models;
using ActionSF.Sync.Api.Configuration;
using Microsoft.Extensions.Options;
using Oracle.ManagedDataAccess.Client;
using System.Globalization;

namespace ActionSF.Sync.Api.Infrastructure.Oracle;

public interface ISyncRepository
{
    Task<(IReadOnlyList<ProdutoDto> Items, long Total)> GetProdutosAsync(SyncQueryParameters parameters, CancellationToken cancellationToken);
    Task<(IReadOnlyList<EstoqueDto> Items, long Total)> GetEstoquesAsync(SyncQueryParameters parameters, CancellationToken cancellationToken);
    Task<(IReadOnlyList<PrecoRegiaoDto> Items, long Total)> GetPrecosRegiaoAsync(SyncQueryParameters parameters, CancellationToken cancellationToken);
}

public sealed class SyncRepository : ISyncRepository
{
    private readonly IOracleConnectionFactory _connectionFactory;
    private readonly SyncOptions _syncOptions;

    public SyncRepository(IOracleConnectionFactory connectionFactory, IOptions<SyncOptions> syncOptions)
    {
        _connectionFactory = connectionFactory;
        _syncOptions = syncOptions.Value;
    }

    public Task<(IReadOnlyList<ProdutoDto> Items, long Total)> GetProdutosAsync(SyncQueryParameters parameters, CancellationToken cancellationToken)
    {
        var innerSql = OracleSqlLoader.Load("Produtos.sql");
        return QueryPagedAsync(
            innerSql,
            "CodigoProduto ASC, Unidade_Empresarial_ID ASC",
            parameters,
            ReadProduto,
            BindCommon,
            cancellationToken);
    }

    public Task<(IReadOnlyList<EstoqueDto> Items, long Total)> GetEstoquesAsync(SyncQueryParameters parameters, CancellationToken cancellationToken)
    {
        var innerSql = OracleSqlLoader.Load("Estoques.sql");
        return QueryPagedAsync(
            innerSql,
            "UNIDADE_EMPRESARIAL_ID ASC, CodigoProduto ASC",
            parameters,
            ReadEstoque,
            (cmd, p) =>
            {
                BindCommon(cmd, p);
                cmd.Parameters.Add("EXIBIR_ESTOQUE", SyncParameterMapper.ToSimNao(p.ExibirEstoque));
            },
            cancellationToken);
    }

    public Task<(IReadOnlyList<PrecoRegiaoDto> Items, long Total)> GetPrecosRegiaoAsync(SyncQueryParameters parameters, CancellationToken cancellationToken)
    {
        var innerSql = OracleSqlLoader.Load("PrecosRegiao.sql");
        return QueryPagedAsync(
            innerSql,
            "UnidadeEmpresarial ASC, codigoRegiao ASC, codigoProduto ASC",
            parameters,
            ReadPrecoRegiao,
            (cmd, p) =>
            {
                BindCommon(cmd, p);
                cmd.Parameters.Add("PRECO_OFERTA", SyncParameterMapper.ToSimNao(p.PrecoOferta));
            },
            cancellationToken);
    }

    private async Task<(IReadOnlyList<T> Items, long Total)> QueryPagedAsync<T>(
        string innerSql,
        string orderBy,
        SyncQueryParameters parameters,
        Func<OracleDataReader, T> map,
        Action<OracleCommand, SyncQueryParameters> bindParameters,
        CancellationToken cancellationToken)
    {
        var page = Math.Max(1, parameters.Page);
        var pageSize = Math.Clamp(parameters.PageSize, 1, _syncOptions.MaxPageSize);
        var startRow = ((page - 1) * pageSize) + 1;
        var endRow = page * pageSize;

        await using var connection = await _connectionFactory.CreateOpenConnectionAsync(cancellationToken);

        var total = await ExecuteCountAsync(connection, innerSql, parameters, bindParameters, cancellationToken);

        var pagedSql = OraclePaginationBuilder.BuildPagedQuery(innerSql, orderBy);
        await using var command = connection.CreateCommand();
        command.BindByName = true;
        command.CommandText = pagedSql;
        command.CommandTimeout = _connectionFactory.CommandTimeoutSeconds;
        bindParameters(command, parameters);
        command.Parameters.Add("START_ROW", startRow);
        command.Parameters.Add("END_ROW", endRow);

        var items = new List<T>();
        await using var reader = (OracleDataReader)await command.ExecuteReaderAsync(cancellationToken);
        while (await reader.ReadAsync(cancellationToken))
            items.Add(map(reader));

        return (items, total);
    }

    private static async Task<long> ExecuteCountAsync(
        OracleConnection connection,
        string innerSql,
        SyncQueryParameters parameters,
        Action<OracleCommand, SyncQueryParameters> bindParameters,
        CancellationToken cancellationToken)
    {
        var countSql = OraclePaginationBuilder.BuildCountQuery(innerSql);
        await using var command = connection.CreateCommand();
        command.BindByName = true;
        command.CommandText = countSql;
        bindParameters(command, parameters);

        var result = await command.ExecuteScalarAsync(cancellationToken);
        return Convert.ToInt64(result, CultureInfo.InvariantCulture);
    }

    private static void BindCommon(OracleCommand command, SyncQueryParameters parameters)
        => SyncParameterMapper.AddCommonParameters(command, parameters);

    private static ProdutoDto ReadProduto(OracleDataReader reader) => new()
    {
        CodigoProduto = reader.GetStringSafe("CODIGOPRODUTO"),
        Descricao = reader.GetStringSafe("DESCRICAO"),
        SiglaEmpresa = reader.GetStringSafe("SIGLA_EMPRESA"),
        Diferenciado = reader.GetStringSafe("DIFERENCIADO"),
        QtdIdeal = reader.GetDecimalSafe("QTDIDEAL"),
        EmbalagemMaior = reader.GetStringSafe("EMBALAGEMMAIOR"),
        QtdNaEmbalagem = reader.GetDecimalSafe("QTDNAEMBALAGEM"),
        EmbalagemMenor = reader.GetStringSafe("EMBALAGEMMENOR"),
        UnidadeConferencia = reader.GetStringSafe("UNIDADECONFERENCIA"),
        FatorConversaoConferencia = reader.GetStringSafe("FATORCONVERSAOCONFERENCIA"),
        CodigoCatalogo = reader.GetStringSafe("CODIGOCATALOGO"),
        CodigoMontadora = reader.GetStringSafe("CODIGOMONTADORA"),
        DepartamentoId = reader.GetStringSafe("DEPARTAMENTO_ID"),
        SecaoId = reader.GetStringSafe("SECAO_ID"),
        CategoriaId = reader.GetStringSafe("CATEGORIA_ID"),
        SubcategoriaId = reader.GetStringSafe("SUBCATEGORIA_ID"),
        GrupoProdutos = reader.GetStringSafe("GRUPOPRODUTOS"),
        AlteraPreco = reader.GetStringSafe("ALTERAPRECO"),
        DataValidade = reader.GetStringSafe("DATAVALIDADE"),
        GrupoMargemRentabilidade = reader.GetStringSafe("GRUPOMARGEMRENTABILIDADE"),
        CodigoTributacaoFiscal = reader.GetStringSafe("CODIGOTRIBUTACAOFISCAL"),
        AliquotaIcms = reader.GetDecimalSafe("ALIQUOTAICMS"),
        TributaIcms = reader.GetStringSafe("TRIBUTAICMS"),
        ReducaoIcms = reader.GetDecimalSafe("REDUCAOICMS"),
        IcmsRetido = reader.GetDecimalSafe("ICMSRETIDO"),
        QtdeEstoque = reader.GetDecimalSafe("QTDEESTOQUE"),
        GrupoFaturaSeparado = reader.GetStringSafe("GRUPOFATURASEPARADO"),
        CgcFornecedor = reader.GetStringSafe("CGCFORNECEDOR"),
        PesoBruto = reader.GetDecimalSafe("PESOBRUTO"),
        AliquotaIpi = reader.GetDecimalSafe("ALIQUOTAIPI"),
        CodBarras = reader.GetStringSafe("CODBARRAS"),
        CodigoSubstituicao = reader.GetStringSafe("CODIGOSUBSTITUICAO"),
        Nacionalidade = reader.GetStringSafe("NACIONALIDADE"),
        CodigoReducao = reader.GetStringSafe("CODIGOREDUCAO"),
        DetalheDescricao = reader.GetStringSafe("DETALHEDESCRICAO"),
        ProdutoId = reader.GetStringSafe("PRODUTO_ID"),
        ClassificacaoFiscal = reader.GetStringSafe("CLASSIFICACAOFISCAL"),
        UnidadeEmpresarialId = reader.GetStringSafe("UNIDADE_EMPRESARIAL_ID")
    };

    private static EstoqueDto ReadEstoque(OracleDataReader reader) => new()
    {
        CodigoProduto = reader.GetStringSafe("CODIGOPRODUTO"),
        Quantidade = reader.GetStringSafe("QTDE"),
        UnidadeEmpresarialId = reader.GetStringSafe("UNIDADE_EMPRESARIAL_ID")
    };

    private static PrecoRegiaoDto ReadPrecoRegiao(OracleDataReader reader) => new()
    {
        UnidadeEmpresarial = reader.GetStringSafe("UNIDADEEMPRESARIAL"),
        CodigoProduto = reader.GetStringSafe("CODIGOPRODUTO"),
        CodigoRegiao = reader.GetStringSafe("CODIGOREGIAO"),
        PrecoVendaEmbalagem = reader.GetDecimalSafe("PRECOVENDAEMBALAGEM"),
        PrecoVendaFracao = reader.GetDecimalSafe("PRECOVENDAFRACAO"),
        SituacaoMercadoria = reader.GetStringSafe("SITUACAOMERCADORIA"),
        DataUltimoPreco = reader.GetDateTimeSafe("DATAULTIMOPRECO"),
        Oferta = reader.GetStringSafe("OFERTA"),
        PercInscRudimentar = reader.GetDecimalSafe("PERCINSCRUDIMENTAR"),
        PercAcrescimoMaximo = reader.GetDecimalSafe("PERCACRESCIMOMAXIMO"),
        PercReducaoIndenizacao = reader.GetDecimalSafe("PERCREDUCAOINDENIZACAO"),
        PrecoCusto = reader.GetDecimalSafe("PRECOCUSTO"),
        PercComissaoProduto = reader.GetDecimalSafe("PERCCOMISSAOPRODUTO"),
        PercDistribuicaoDiferenciada = reader.GetDecimalSafe("PERCDISTRIBUICAODIFERENCIADA"),
        PercDescontoMaximo = reader.GetDecimalSafe("PERCDESCONTOMAXIMO"),
        PrecoVendaEmbalagemOferta = reader.GetDecimalSafe("PRECOVENDAEMBALAGEMOFERTA")
    };
}

internal static class OracleDataReaderExtensions
{
    public static string GetStringSafe(this OracleDataReader reader, string column)
    {
        var ordinal = reader.GetOrdinal(column);
        return reader.IsDBNull(ordinal) ? string.Empty : Convert.ToString(reader.GetValue(ordinal), CultureInfo.InvariantCulture) ?? string.Empty;
    }

    public static decimal? GetDecimalSafe(this OracleDataReader reader, string column)
    {
        var ordinal = reader.GetOrdinal(column);
        if (reader.IsDBNull(ordinal))
            return null;

        return Convert.ToDecimal(reader.GetValue(ordinal), CultureInfo.InvariantCulture);
    }

    public static DateTime? GetDateTimeSafe(this OracleDataReader reader, string column)
    {
        var ordinal = reader.GetOrdinal(column);
        if (reader.IsDBNull(ordinal))
            return null;

        return reader.GetDateTime(ordinal);
    }
}
