using ActionSF.Sync.Api.Infrastructure.Oracle;

namespace ActionSF.Sync.Api.Tests;

public class OraclePaginationBuilderTests
{
    [Fact]
    public void BuildPagedQuery_DeveUsarRowNumber_ParaOracle11g()
    {
        var sql = OraclePaginationBuilder.BuildPagedQuery("SELECT 1 FROM DUAL", "CodigoProduto ASC");

        Assert.Contains("ROW_NUMBER() OVER (ORDER BY CodigoProduto ASC)", sql);
        Assert.Contains("WHERE RN BETWEEN :START_ROW AND :END_ROW", sql);
    }

    [Fact]
    public void ToSimNao_DeveConverterBooleanos()
    {
        Assert.Equal("Sim", SyncParameterMapper.ToSimNao(true));
        Assert.Equal("Nao", SyncParameterMapper.ToSimNao(false));
    }
}
