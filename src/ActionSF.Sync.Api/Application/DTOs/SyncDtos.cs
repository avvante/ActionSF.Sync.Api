namespace ActionSF.Sync.Api.Application.DTOs;

public sealed class ProdutoDto
{
    public string CodigoProduto { get; set; } = string.Empty;
    public string? Descricao { get; set; }
    public string? SiglaEmpresa { get; set; }
    public string? Diferenciado { get; set; }
    public decimal? QtdIdeal { get; set; }
    public string? EmbalagemMaior { get; set; }
    public decimal? QtdNaEmbalagem { get; set; }
    public string? EmbalagemMenor { get; set; }
    public string? UnidadeConferencia { get; set; }
    public string? FatorConversaoConferencia { get; set; }
    public string? CodigoCatalogo { get; set; }
    public string? CodigoMontadora { get; set; }
    public string? DepartamentoId { get; set; }
    public string? SecaoId { get; set; }
    public string? CategoriaId { get; set; }
    public string? SubcategoriaId { get; set; }
    public string? GrupoProdutos { get; set; }
    public string? AlteraPreco { get; set; }
    public string? DataValidade { get; set; }
    public string? GrupoMargemRentabilidade { get; set; }
    public string? CodigoTributacaoFiscal { get; set; }
    public decimal? AliquotaIcms { get; set; }
    public string? TributaIcms { get; set; }
    public decimal? ReducaoIcms { get; set; }
    public decimal? IcmsRetido { get; set; }
    public decimal? QtdeEstoque { get; set; }
    public string? GrupoFaturaSeparado { get; set; }
    public string? CgcFornecedor { get; set; }
    public decimal? PesoBruto { get; set; }
    public decimal? AliquotaIpi { get; set; }
    public string? CodBarras { get; set; }
    public string? CodigoSubstituicao { get; set; }
    public string? Nacionalidade { get; set; }
    public string? CodigoReducao { get; set; }
    public string? DetalheDescricao { get; set; }
    public string? ProdutoId { get; set; }
    public string? ClassificacaoFiscal { get; set; }
    public string? UnidadeEmpresarialId { get; set; }
}

public sealed class EstoqueDto
{
    public string CodigoProduto { get; set; } = string.Empty;
    public string? Quantidade { get; set; }
    public string? UnidadeEmpresarialId { get; set; }
}

public sealed class PrecoRegiaoDto
{
    public string? UnidadeEmpresarial { get; set; }
    public string CodigoProduto { get; set; } = string.Empty;
    public string? CodigoRegiao { get; set; }
    public decimal? PrecoVendaEmbalagem { get; set; }
    public decimal? PrecoVendaFracao { get; set; }
    public string? SituacaoMercadoria { get; set; }
    public DateTime? DataUltimoPreco { get; set; }
    public string? Oferta { get; set; }
    public decimal? PercInscRudimentar { get; set; }
    public decimal? PercAcrescimoMaximo { get; set; }
    public decimal? PercReducaoIndenizacao { get; set; }
    public decimal? PrecoCusto { get; set; }
    public decimal? PercComissaoProduto { get; set; }
    public decimal? PercDistribuicaoDiferenciada { get; set; }
    public decimal? PercDescontoMaximo { get; set; }
    public decimal? PrecoVendaEmbalagemOferta { get; set; }
}
