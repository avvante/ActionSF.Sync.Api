using ActionSF.Sync.Api.Application.DTOs;
using ActionSF.Sync.Api.Application.Models;
using ActionSF.Sync.Api.Configuration;
using ActionSF.Sync.Api.Infrastructure.Oracle;
using Microsoft.Extensions.Options;
using Oracle.ManagedDataAccess.Client;

namespace ActionSF.Sync.Api.Infrastructure.Security;

public interface IAuthService
{
    Task<AuthenticatedUserContext?> AuthenticateAsync(LoginRequestDto request, CancellationToken cancellationToken);
}

public sealed class AuthService : IAuthService
{
    private readonly AuthOptions _authOptions;
    private readonly IOracleConnectionFactory _connectionFactory;

    public AuthService(IOptions<AuthOptions> authOptions, IOracleConnectionFactory connectionFactory)
    {
        _authOptions = authOptions.Value;
        _connectionFactory = connectionFactory;
    }

    public async Task<AuthenticatedUserContext?> AuthenticateAsync(LoginRequestDto request, CancellationToken cancellationToken)
    {
        if (string.IsNullOrWhiteSpace(request.Usuario) || string.IsNullOrWhiteSpace(request.Senha))
            return null;

        if (!_authOptions.ValidateAgainstOracle)
            return AuthenticateDevelopmentUser(request);

        await using var connection = await _connectionFactory.CreateOpenConnectionAsync(cancellationToken);
        await using var command = connection.CreateCommand();
        command.BindByName = true;
        command.CommandText = """
            SELECT u.usro_usuario AS USUARIO,
                   v.vendedor_id AS VENDEDOR_ID,
                   v.supervisor_id AS SUPERVISOR_ID
              FROM usuario u
              JOIN funcionario f ON u.funcionario_id = f.funcionario_id
              JOIN parceiro p ON p.parceiro_id = f.funcionario_id
              JOIN vendedor v ON v.vendedor_id = p.parceiro_id
             WHERE u.status = 'Ativo'
               AND p.prcr_vendedor = 'Sim'
               AND v.status = 'Ativo'
               AND u.usro_usuario = :USUARIO
               AND fnc_criptografia(u.usro_senha, 0) = :SENHA
            """;

        command.Parameters.Add("USUARIO", request.Usuario.Trim());
        command.Parameters.Add("SENHA", request.Senha);

        await using var reader = (OracleDataReader)await command.ExecuteReaderAsync(cancellationToken);
        if (!await reader.ReadAsync(cancellationToken))
            return null;

        return new AuthenticatedUserContext
        {
            Usuario = reader.GetString(0),
            VendedorId = Convert.ToString(reader.GetValue(1)) ?? string.Empty,
            SupervisorId = Convert.ToString(reader.GetValue(2)) ?? string.Empty,
            DeviceId = request.DeviceId
        };
    }

    private static AuthenticatedUserContext AuthenticateDevelopmentUser(LoginRequestDto request)
    {
        if (!string.Equals(request.Usuario, "dev", StringComparison.OrdinalIgnoreCase) ||
            request.Senha != "dev123")
            return null;

        return new AuthenticatedUserContext
        {
            Usuario = request.Usuario,
            VendedorId = "1",
            SupervisorId = "1",
            DeviceId = request.DeviceId
        };
    }
}

public interface ITokenService
{
    string CreateToken(AuthenticatedUserContext user);
}

public sealed class TokenService : ITokenService
{
    private readonly JwtOptions _options;

    public TokenService(IOptions<JwtOptions> options)
    {
        _options = options.Value;
    }

    public string CreateToken(AuthenticatedUserContext user)
    {
        var claims = new[]
        {
            new System.Security.Claims.Claim(System.Security.Claims.ClaimTypes.Name, user.Usuario),
            new System.Security.Claims.Claim("vendedorId", user.VendedorId),
            new System.Security.Claims.Claim("supervisorId", user.SupervisorId),
            new System.Security.Claims.Claim("deviceId", user.DeviceId ?? string.Empty)
        };

        var key = new Microsoft.IdentityModel.Tokens.SymmetricSecurityKey(
            System.Text.Encoding.UTF8.GetBytes(_options.SigningKey));
        var credentials = new Microsoft.IdentityModel.Tokens.SigningCredentials(
            key, Microsoft.IdentityModel.Tokens.SecurityAlgorithms.HmacSha256);

        var token = new System.IdentityModel.Tokens.Jwt.JwtSecurityToken(
            issuer: _options.Issuer,
            audience: _options.Audience,
            claims: claims,
            expires: DateTime.UtcNow.AddMinutes(_options.ExpirationMinutes),
            signingCredentials: credentials);

        return new System.IdentityModel.Tokens.Jwt.JwtSecurityTokenHandler().WriteToken(token);
    }
}

public static class AuthorizationExtensions
{
    public static bool CanAccessVendor(this System.Security.Claims.ClaimsPrincipal user, string requestedVendedorId, string requestedSupervisorId)
    {
        var tokenVendedorId = user.FindFirst("vendedorId")?.Value;
        var tokenSupervisorId = user.FindFirst("supervisorId")?.Value;

        if (string.IsNullOrWhiteSpace(tokenVendedorId) || string.IsNullOrWhiteSpace(tokenSupervisorId))
            return false;

        var sameSupervisorView = string.Equals(requestedSupervisorId, requestedVendedorId, StringComparison.Ordinal);
        if (sameSupervisorView)
            return string.Equals(tokenSupervisorId, requestedSupervisorId, StringComparison.Ordinal);

        return string.Equals(tokenVendedorId, requestedVendedorId, StringComparison.Ordinal);
    }
}
