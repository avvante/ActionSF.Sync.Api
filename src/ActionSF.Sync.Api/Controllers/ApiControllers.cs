using ActionSF.Sync.Api.Application.DTOs;
using ActionSF.Sync.Api.Application.Models;
using ActionSF.Sync.Api.Application.Services;
using ActionSF.Sync.Api.Configuration;
using ActionSF.Sync.Api.Infrastructure.Security;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.Extensions.Options;

namespace ActionSF.Sync.Api.Controllers;

[ApiController]
[Route("api/v1/auth")]
public sealed class AuthController : ControllerBase
{
    private readonly IAuthService _authService;
    private readonly ITokenService _tokenService;
    private readonly JwtOptions _jwtOptions;

    public AuthController(IAuthService authService, ITokenService tokenService, IOptions<JwtOptions> jwtOptions)
    {
        _authService = authService;
        _tokenService = tokenService;
        _jwtOptions = jwtOptions.Value;
    }

    [AllowAnonymous]
    [HttpPost("token")]
    [ProducesResponseType(typeof(LoginResponseDto), StatusCodes.Status200OK)]
    [ProducesResponseType(StatusCodes.Status401Unauthorized)]
    public async Task<IActionResult> Login([FromBody] LoginRequestDto request, CancellationToken cancellationToken)
    {
        var user = await _authService.AuthenticateAsync(request, cancellationToken);
        if (user is null)
            return Unauthorized(new { message = "Usuário ou senha inválidos." });

        var token = _tokenService.CreateToken(user);
        return Ok(new LoginResponseDto
        {
            AccessToken = token,
            ExpiresIn = _jwtOptions.ExpirationMinutes * 60,
            VendedorId = user.VendedorId,
            SupervisorId = user.SupervisorId
        });
    }
}

[ApiController]
[Authorize]
[Route("api/v1/sync")]
public sealed class SyncController : ControllerBase
{
    private readonly ISyncService _syncService;
    private readonly SyncOptions _syncOptions;

    public SyncController(ISyncService syncService, IOptions<SyncOptions> syncOptions)
    {
        _syncService = syncService;
        _syncOptions = syncOptions.Value;
    }

    [HttpGet("produtos")]
    public async Task<IActionResult> GetProdutos([FromQuery] SyncQueryRequest query, CancellationToken cancellationToken)
    {
        if (!AuthorizeVendor(query.VendedorId, query.SupervisorId))
            return Forbid();

        var response = await _syncService.GetProdutosAsync(ToParameters(query), HttpContext.TraceIdentifier, cancellationToken);
        return Ok(response);
    }

    [HttpGet("estoques")]
    public async Task<IActionResult> GetEstoques([FromQuery] SyncQueryRequest query, CancellationToken cancellationToken)
    {
        if (!AuthorizeVendor(query.VendedorId, query.SupervisorId))
            return Forbid();

        var response = await _syncService.GetEstoquesAsync(ToParameters(query), HttpContext.TraceIdentifier, cancellationToken);
        return Ok(response);
    }

    [HttpGet("precos-regiao")]
    public async Task<IActionResult> GetPrecosRegiao([FromQuery] SyncQueryRequest query, CancellationToken cancellationToken)
    {
        if (!AuthorizeVendor(query.VendedorId, query.SupervisorId))
            return Forbid();

        var response = await _syncService.GetPrecosRegiaoAsync(ToParameters(query), HttpContext.TraceIdentifier, cancellationToken);
        return Ok(response);
    }

    [HttpPost("atualizacao-parcial")]
    public async Task<IActionResult> PostAtualizacaoParcial([FromBody] AtualizacaoParcialRequestDto request, CancellationToken cancellationToken)
    {
        if (!AuthorizeVendor(request.VendedorId, request.SupervisorId))
            return Forbid();

        if (request.PageSize <= 0)
            request.PageSize = _syncOptions.DefaultPageSize;

        var response = await _syncService.GetAtualizacaoParcialAsync(request, HttpContext.TraceIdentifier, cancellationToken);
        return Ok(response);
    }

    private bool AuthorizeVendor(string vendedorId, string supervisorId)
        => User.CanAccessVendor(vendedorId, supervisorId);

    private static SyncQueryParameters ToParameters(SyncQueryRequest query) => new()
    {
        VendedorId = query.VendedorId,
        SupervisorId = query.SupervisorId,
        ComEstoque = query.ComEstoque,
        ExibirEstoque = query.ExibirEstoque,
        PrecoOferta = query.PrecoOferta,
        AplicarControleVfe = query.AplicarControleVfe,
        ControleVfeId = query.ControleVfeId,
        Page = query.Page,
        PageSize = query.PageSize
    };
}

public sealed class SyncQueryRequest
{
    public string VendedorId { get; set; } = string.Empty;
    public string SupervisorId { get; set; } = string.Empty;
    public bool ComEstoque { get; set; } = true;
    public bool ExibirEstoque { get; set; } = true;
    public bool PrecoOferta { get; set; } = true;
    public bool AplicarControleVfe { get; set; }
    public long? ControleVfeId { get; set; }
    public int Page { get; set; } = 1;
    public int PageSize { get; set; } = 1000;
}
