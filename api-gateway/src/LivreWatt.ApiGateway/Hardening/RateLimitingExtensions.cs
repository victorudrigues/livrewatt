using System.Globalization;
using System.Security.Claims;
using System.Threading.RateLimiting;
using Microsoft.AspNetCore.RateLimiting;

namespace LivreWatt.ApiGateway.Hardening;

// Limite por usuário autenticado (sub) e, para anônimos, por IP. O limite fica no gateway
// porque é a camada compartilhada: em cada serviço ele valeria por instância. Atrás de um
// proxy, o IP só é confiável com ForwardedHeaders configurado para os proxies conhecidos.
public static class RateLimitingExtensions
{
    private const int Segments = 6;
    private static readonly TimeSpan WindowLength = TimeSpan.FromMinutes(1);
    private static readonly TimeSpan SegmentLength = WindowLength / Segments;

    public static IServiceCollection AddGatewayRateLimiting(this IServiceCollection services, IConfiguration configuration)
    {
        var authenticated = configuration.GetValue("RateLimiting:AuthenticatedPerMinute", 300);
        var anonymous = configuration.GetValue("RateLimiting:AnonymousPerMinute", 60);

        services.AddRateLimiter(options =>
        {
            options.GlobalLimiter = PartitionedRateLimiter.Create<HttpContext, string>(context =>
            {
                var sub = context.User.FindFirstValue("sub");

                return sub is not null
                    ? RateLimitPartition.GetSlidingWindowLimiter("user:" + sub, _ => Window(authenticated))
                    : RateLimitPartition.GetSlidingWindowLimiter(
                        "ip:" + (context.Connection.RemoteIpAddress?.ToString() ?? "desconhecido"), _ => Window(anonymous));
            });

            options.OnRejected = async (rejected, ct) =>
            {
                var response = rejected.HttpContext.Response;
                response.StatusCode = StatusCodes.Status429TooManyRequests;

                // A janela deslizante não informa o tempo de espera; um segmento (10 s) é quando a
                // próxima vaga pode abrir.
                var retryAfter = rejected.Lease.TryGetMetadata(MetadataName.RetryAfter, out var informed)
                    ? informed
                    : SegmentLength;
                response.Headers.RetryAfter = ((int)Math.Ceiling(retryAfter.TotalSeconds)).ToString(CultureInfo.InvariantCulture);

                await response.WriteAsJsonAsync(new
                {
                    title = "Muitas requisições",
                    status = StatusCodes.Status429TooManyRequests,
                    detail = "Aguarde alguns instantes e tente de novo."
                }, ct);
            };
        });

        return services;
    }

    private static SlidingWindowRateLimiterOptions Window(int permitsPerMinute) => new()
    {
        PermitLimit = permitsPerMinute,
        Window = WindowLength,
        SegmentsPerWindow = Segments,
        QueueLimit = 0
    };
}
