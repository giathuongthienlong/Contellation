// Thêm mới: Middleware giới hạn tần suất gọi /api/hrm/auth/login theo IP thuần .NET BCL (net6.0) để chống brute-force.
using Contellation.API.Extensions.Response;
using System.Collections.Concurrent;
using System.Text.Json;

namespace Contellation.API.Middleware
{
    public sealed class LoginRateLimitMiddleware
    {
        private readonly RequestDelegate _next;
        private readonly int _maxAttempts;
        private readonly TimeSpan _window;
        private static readonly ConcurrentDictionary<string, ConcurrentQueue<DateTime>> _buckets = new();

        public LoginRateLimitMiddleware(RequestDelegate next, int maxAttempts = 15, int windowSeconds = 60)
        {
            _next = next;
            _maxAttempts = Math.Max(3, maxAttempts);
            _window = TimeSpan.FromSeconds(Math.Max(10, windowSeconds));
        }

        public async Task InvokeAsync(HttpContext context)
        {
            if (HttpMethods.IsPost(context.Request.Method) &&
                context.Request.Path.StartsWithSegments("/api/hrm/auth/login", StringComparison.OrdinalIgnoreCase))
            {
                string ip = context.Connection.RemoteIpAddress?.ToString() ?? "unknown";
                DateTime now = DateTime.UtcNow;
                ConcurrentQueue<DateTime> queue = _buckets.GetOrAdd(ip, _ => new ConcurrentQueue<DateTime>());

                while (queue.TryPeek(out DateTime oldest) && now - oldest > _window)
                    queue.TryDequeue(out _);

                if (queue.Count >= _maxAttempts)
                {
                    context.Response.StatusCode = StatusCodes.Status429TooManyRequests;
                    context.Response.ContentType = "application/json; charset=utf-8";
                    string json = JsonSerializer.Serialize(
                        ResponseExtention<object>.Fail("Bạn đã thử đăng nhập quá nhiều lần. Vui lòng đợi một phút.", "RATE_LIMITED"));
                    await context.Response.WriteAsync(json).ConfigureAwait(false);
                    return;
                }

                queue.Enqueue(now);
            }

            await _next(context).ConfigureAwait(false);
        }
    }
}
