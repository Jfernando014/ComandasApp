namespace ComandasApp.Security
{
    public class StaffBearerAuthMiddleware
    {
        private readonly RequestDelegate _next;

        public StaffBearerAuthMiddleware(RequestDelegate next)
        {
            _next = next;
        }

        public async Task InvokeAsync(HttpContext context, StaffTokenService tokenService)
        {
            var token = ExtractToken(context.Request);
            if (!string.IsNullOrWhiteSpace(token))
            {
                var principal = tokenService.ValidateToken(token);
                if (principal is not null)
                {
                    context.User = principal;
                }
            }

            await _next(context);
        }

        private static string? ExtractToken(HttpRequest request)
        {
            if (request.Headers.TryGetValue("Authorization", out var authHeader))
            {
                var value = authHeader.ToString();
                if (value.StartsWith("Bearer ", StringComparison.OrdinalIgnoreCase))
                {
                    return value["Bearer ".Length..].Trim();
                }
            }

            // Soporte para WebSockets / SignalR (/orderhub?access_token=...)
            if (request.Path.StartsWithSegments("/orderhub") &&
                request.Query.TryGetValue("access_token", out var accessToken))
            {
                return accessToken.ToString();
            }

            return null;
        }
    }
}
