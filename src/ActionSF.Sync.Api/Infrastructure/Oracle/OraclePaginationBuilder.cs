using Oracle.ManagedDataAccess.Client;

namespace ActionSF.Sync.Api.Infrastructure.Oracle;

public static class OraclePaginationBuilder
{
    /// <summary>
    /// Paginação compatível com Oracle 11gR2 usando ROW_NUMBER().
    /// </summary>
    public static string BuildPagedQuery(string innerSql, string orderByClause)
    {
        return $"""
            SELECT * FROM (
                SELECT q.*, ROW_NUMBER() OVER (ORDER BY {orderByClause}) RN
                FROM (
                    {innerSql}
                ) q
            )
            WHERE RN BETWEEN :START_ROW AND :END_ROW
            """;
    }

    public static string BuildCountQuery(string innerSql)
    {
        return $"""
            SELECT COUNT(1) AS TOTAL_ITEMS FROM (
                {innerSql}
            )
            """;
    }
}

public static class OracleSqlLoader
{
    public static string Load(string fileName)
    {
        var basePath = Path.Combine(AppContext.BaseDirectory, "Infrastructure", "Oracle", "Sql");
        var fullPath = Path.Combine(basePath, fileName);

        if (!File.Exists(fullPath))
            throw new FileNotFoundException($"Arquivo SQL não encontrado: {fullPath}");

        return File.ReadAllText(fullPath);
    }
}

public static class SyncParameterMapper
{
    public static string ToSimNao(bool value) => value ? "Sim" : "Nao";

    public static void AddCommonParameters(
        OracleCommand command,
        Application.Models.SyncQueryParameters parameters)
    {
        command.BindByName = true;
        command.Parameters.Add("VENDEDOR_ID", parameters.VendedorId);
        command.Parameters.Add("SUPERVISOR_ID", parameters.SupervisorId);
        command.Parameters.Add("COM_ESTOQUE", ToSimNao(parameters.ComEstoque));
        command.Parameters.Add("APLICAR_CONTROLE_VFE", ToSimNao(parameters.AplicarControleVfe));
        command.Parameters.Add("CONTROLE_VFE_ID", parameters.ControleVfeId ?? (object)DBNull.Value);
    }
}
