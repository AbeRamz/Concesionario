namespace Concesionario.Middleware
{
    public class ApiKeyMiddleware
    {
        private readonly RequestDelegate _next;
        private readonly IConfiguration _configuration;
        private const string API_KEY_HEADER = "X-API-Key";

        public ApiKeyMiddleware(RequestDelegate next, IConfiguration configuration)
        {
            _next = next;
            _configuration = configuration;
        }

        public async Task InvokeAsync(HttpContext context)
        {
            // Solo aplica a rutas /api/
            if (context.Request.Path.StartsWithSegments("/api") &&
                !context.Request.Path.StartsWithSegments("/api/docs") &&
                !context.Request.Path.StartsWithSegments("/swagger"))
            {
                // Verificar si viene el header
                if (!context.Request.Headers.TryGetValue(API_KEY_HEADER, out var apiKeyHeader))
                {
                    context.Response.StatusCode = 401;
                    context.Response.ContentType = "application/json";
                    await context.Response.WriteAsync("{\"success\": false, \"message\": \"API Key requerida. Agrega el header X-API-Key.\"}");
                    return;
                }

                // Verificar si la key es correcta
                var apiKey = _configuration["ApiSettings:ApiKey"];
                if (!apiKey.Equals(apiKeyHeader))
                {
                    context.Response.StatusCode = 403;
                    context.Response.ContentType = "application/json";
                    await context.Response.WriteAsync("{\"success\": false, \"message\": \"API Key inválida.\"}");
                    return;
                }
            }

            await _next(context);
        }
    }
}