using System.Net;
using System.Text.Json;

namespace ActionSF.Sync.Api.Middleware;

public sealed class ExceptionHandlingMiddleware
{
    private readonly RequestDelegate _next;
    private readonly ILogger<ExceptionHandlingMiddleware> _logger;

    public ExceptionHandlingMiddleware(RequestDelegate next, ILogger<ExceptionHandlingMiddleware> logger)
    {
        _next = next;
        _logger = logger;
    }

    public async Task InvokeAsync(HttpContext context)
    {
        try
        {
            await _next(context);
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Erro não tratado. RequestId={RequestId}", context.TraceIdentifier);
            await WriteErrorAsync(context, HttpStatusCode.InternalServerError, "INTERNAL_ERROR", "Ocorreu um erro ao processar a solicitação.");
        }
    }

    public static Task WriteErrorAsync(HttpContext context, HttpStatusCode statusCode, string code, string message)
    {
        context.Response.StatusCode = (int)statusCode;
        context.Response.ContentType = "application/json";

        var payload = new
        {
            success = false,
            entity = string.Empty,
            generatedAt = DateTimeOffset.Now.ToString("o"),
            requestId = context.TraceIdentifier,
            data = Array.Empty<object>(),
            errors = new[]
            {
                new
                {
                    code,
                    message,
                    detail = "Detalhes técnicos somente no log do servidor."
                }
            }
        };

        return context.Response.WriteAsync(JsonSerializer.Serialize(payload));
    }
}
