using System.Net;
using Microsoft.AspNetCore.HttpOverrides;

namespace LivreWatt.ApiGateway.Hardening;

// Atrás de um proxy que termina o TLS, o gateway recebe HTTP vindo do proxy. Sem os cabeçalhos
// encaminhados, o redirect_uri do login sairia com http:// e o limite por IP contaria o IP do
// proxy. Só proxies declarados são ouvidos: aceitar X-Forwarded-For de qualquer origem deixaria
// o cliente escolher o próprio IP e driblar o limite de requisições.
public static class ForwardedHeadersExtensions
{
    public static IServiceCollection AddTrustedForwardedHeaders(this IServiceCollection services, IConfiguration configuration)
    {
        var section = configuration.GetSection("ForwardedHeaders");

        services.Configure<ForwardedHeadersOptions>(options =>
        {
            options.ForwardedHeaders = ForwardedHeaders.XForwardedFor | ForwardedHeaders.XForwardedProto;
            // Um salto: só o proxy imediatamente à frente do gateway.
            options.ForwardLimit = 1;

            foreach (var proxy in section.GetSection("KnownProxies").Get<string[]>() ?? [])
                options.KnownProxies.Add(IPAddress.Parse(proxy));

            foreach (var network in section.GetSection("KnownNetworks").Get<string[]>() ?? [])
                options.KnownIPNetworks.Add(System.Net.IPNetwork.Parse(network));
        });

        return services;
    }
}
