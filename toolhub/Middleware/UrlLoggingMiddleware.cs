namespace toolhub.Middleware;

public class UrlLoggingMiddleware
{
    private readonly RequestDelegate _next;

    public UrlLoggingMiddleware(RequestDelegate next)
    {
        _next = next;
    }

    public async Task InvokeAsync(HttpContext context)
    {
        string url = $"{context.Request.Scheme}://{context.Request.Host}{context.Request.Path}{context.Request.QueryString}";
        Console.WriteLine($"[{DateTime.UtcNow:yyyy-MM-dd HH:mm:ss}] {context.Request.Method} {url}");

        await _next(context);
    }
}
