namespace Erp.Api.Security;

/// <summary>
/// Maps application exceptions to the API's small error envelope so endpoints stay free of
/// repetitive try/catch blocks.
/// </summary>
public sealed class SecurityExceptionMiddleware(RequestDelegate next, ILogger<SecurityExceptionMiddleware> logger)
{
    public async Task InvokeAsync(HttpContext context)
    {
        try
        {
            await next(context);
        }
        catch (OperationCanceledException) when (context.RequestAborted.IsCancellationRequested)
        {
            throw;
        }
        catch (KeyNotFoundException exception)
        {
            await WriteAsync(context, StatusCodes.Status404NotFound, "not_found", exception.Message);
        }
        catch (ArgumentException exception)
        {
            await WriteAsync(context, StatusCodes.Status400BadRequest, "invalid_request", exception.Message);
        }
        catch (InvalidOperationException exception)
        {
            await WriteAsync(context, StatusCodes.Status409Conflict, "conflict", exception.Message);
        }
        catch (Exception exception)
        {
            logger.LogError(exception, "Unhandled API error for {Method} {Path}", context.Request.Method, context.Request.Path);
            await WriteAsync(context, StatusCodes.Status500InternalServerError, "server_error", "An unexpected error occurred.");
        }
    }

    private static async Task WriteAsync(HttpContext context, int status, string code, string message)
    {
        if (context.Response.HasStarted)
        {
            return;
        }

        context.Response.Clear();
        context.Response.StatusCode = status;
        await context.Response.WriteAsJsonAsync(new { code, message });
    }
}
