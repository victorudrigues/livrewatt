using System.Security.Claims;
using Microsoft.AspNetCore.Authentication.JwtBearer;
using Microsoft.AspNetCore.Authorization;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Options;
using Microsoft.IdentityModel.Tokens;

namespace LivreWatt.BuildingBlocks.Security;

// Segurança comum aos serviços: valida o access token emitido pelo provedor de identidade
// (JwtBearer) e registra as políticas por perfil. Cada serviço valida o token por conta
// própria, mesmo atrás do gateway (defesa em profundidade): o serviço é a barreira
// que não dá para contornar chamando a porta dele direto.
public static class SecurityExtensions
{
    // Tipo da claim de role depois do mapeamento. Como MapInboundClaims é false,
    // os nomes das claims ficam como vêm no token, e este é o nome que escolhemos para os perfis.
    public const string RoleClaimType = "role";

    // Nome legível do usuário no token do Keycloak.
    public const string NameClaimType = "preferred_username";

    public static IServiceCollection AddLivreWattSecurity(
        this IServiceCollection services, IConfiguration configuration)
    {
        // Sem Authority ou Audience a API não sobe: melhor falhar na partida do que
        // aceitar requisições com a validação mal configurada.
        services.AddOptions<JwtAuthenticationOptions>()
            .Bind(configuration.GetSection(JwtAuthenticationOptions.SectionName))
            .ValidateDataAnnotations()
            .ValidateOnStart();

        services.AddAuthentication(JwtBearerDefaults.AuthenticationScheme)
            .AddJwtBearer();

        services.AddOptions<JwtBearerOptions>(JwtBearerDefaults.AuthenticationScheme)
            .Configure<IOptions<JwtAuthenticationOptions>>((jwt, settings) =>
            {
                var options = settings.Value;

                jwt.Authority = options.Authority;
                if (!string.IsNullOrWhiteSpace(options.MetadataAddress))
                    jwt.MetadataAddress = options.MetadataAddress;
                jwt.Audience = options.Audience;
                jwt.RequireHttpsMetadata = options.RequireHttpsMetadata;

                // Mantém os nomes das claims como o provedor emite (sub, preferred_username),
                // sem a tradução legada para os nomes longos do WS-Federation.
                jwt.MapInboundClaims = false;

                var validation = jwt.TokenValidationParameters;
                validation.ValidateIssuer = true;
                validation.ValidateAudience = true;
                validation.ValidateLifetime = true;
                validation.ValidateIssuerSigningKey = true;
                validation.RequireExpirationTime = true;
                validation.RequireSignedTokens = true;

                // Só RS256, o algoritmo do Keycloak. Fecha a porta para token sem assinatura
                // (alg none) e para a troca de algoritmo (HS256 assinado com a chave pública).
                validation.ValidAlgorithms = [SecurityAlgorithms.RsaSha256];

                // O padrão é 5 minutos, o mesmo tempo de vida do access token. 30 segundos
                // bastam para diferença de relógio e não dobram a vida de um token roubado.
                validation.ClockSkew = TimeSpan.FromSeconds(30);

                validation.NameClaimType = NameClaimType;
                validation.RoleClaimType = RoleClaimType;

                jwt.Events = new JwtBearerEvents
                {
                    // Roda só depois de assinatura, emissor, audiência e validade conferidos.
                    OnTokenValidated = context =>
                    {
                        if (context.Principal?.Identity is ClaimsIdentity identity)
                            RoleClaimsMapper.AddRoles(identity, options.RoleClaimPath);

                        return Task.CompletedTask;
                    }
                };
            });

        services.AddAuthorizationBuilder()
            // Negar por padrão: endpoint sem política explícita exige usuário autenticado.
            // Endpoint público precisa declarar AllowAnonymous.
            .SetFallbackPolicy(new AuthorizationPolicyBuilder()
                .RequireAuthenticatedUser()
                .Build())
            .AddPolicy(LivreWattPolicies.CanRead, policy => policy
                .RequireAuthenticatedUser()
                .RequireRole(LivreWattRoles.Leitura, LivreWattRoles.Operador, LivreWattRoles.Gestor))
            .AddPolicy(LivreWattPolicies.CanOperate, policy => policy
                .RequireAuthenticatedUser()
                .RequireRole(LivreWattRoles.Operador, LivreWattRoles.Gestor))
            .AddPolicy(LivreWattPolicies.CanManage, policy => policy
                .RequireAuthenticatedUser()
                .RequireRole(LivreWattRoles.Gestor));

        return services;
    }
}
