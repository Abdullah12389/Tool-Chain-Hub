using System.Collections.Concurrent;

namespace toolhub.Middleware;

public class RateLimitingMiddleware
{
    private const int MaxRequestsPerSecond = 20;
    private readonly RequestDelegate _next;
    private readonly ConcurrentDictionary<string, ClientWindow> _clients = new();

    private sealed class ClientWindow
    {
        public long SecondBucket;
        public int Count;
    }

    public RateLimitingMiddleware(RequestDelegate next)
    {
        _next = next;
    }

    public async Task InvokeAsync(HttpContext context)
    {
        string clientKey = context.Connection.RemoteIpAddress?.ToString() ?? "unknown";
        long currentSecond = DateTimeOffset.UtcNow.ToUnixTimeSeconds();

        var window = _clients.GetOrAdd(clientKey, _ => new ClientWindow { SecondBucket = currentSecond, Count = 0 });

        bool limitExceeded;
        lock (window)
        {
            if (window.SecondBucket != currentSecond)
            {
                window.SecondBucket = currentSecond;
                window.Count = 0;
            }

            window.Count++;
            limitExceeded = window.Count > MaxRequestsPerSecond;
        }

        if (limitExceeded)
        {
            context.Response.StatusCode = StatusCodes.Status429TooManyRequests;
            context.Response.Headers["Retry-After"] = "1";
            context.Response.ContentType = "application/json";
            await context.Response.WriteAsync("{\"error\":\"Rate limit exceeded. Maximum 20 requests per second allowed.\"}");
            return;
        }

        await _next(context);
    }
}
