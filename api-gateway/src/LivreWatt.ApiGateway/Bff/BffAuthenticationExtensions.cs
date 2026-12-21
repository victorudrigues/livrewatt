using System.Security.Claims;
using Duende.AccessTokenManagement.OpenIdConnect;
using LivreWatt.BuildingBlocks.Security;
using Microsoft.AspNetCore.Authentication;
using Microsoft.AspNetCore.Authentication.Cookies;
using Microsoft.AspNetCore.Authentication.OpenIdConnect;
using Microsoft.Extensions.DependencyInjection.Extensions;
using Microsoft.Extensions.Options;
using Microsoft.IdentityModel.Protocols.OpenIdConnect;

namespace LivreWatt.ApiGateway.Bff;

// O gateway é o cliente OIDC (confidencial) e guarda os tokens na sessão do servidor.
// O navegador recebe só um cookie HttpOnly: nenhum token fica ao alcance de JavaScript.
public static class BffAuthenticationExtensions
{
    // __Host-Http- (draft-ietf-httpbis-layered-cookies; RFC 10017 recomenda): além das regras do
    // __Host-, o navegador exige HttpOnly e recusa o cookie gravado por script. Navegador sem
    // suporte ao prefixo novo ainda aplica o __Host-.
    public const string CookieName = "__Host-Http-livrewatt";

    public static IServiceCollection AddBffAuthentication(this IServiceCollection services, IConfiguration configuration)
    {
        services.AddOptions<OidcSettings>()
            .Bind(configuration.GetSection(OidcSettings.SectionName))
            .ValidateDataAnnotations()
            .ValidateOnStart();

        // Em memória basta para uma instância. Com mais de uma, troque por um cache distribuído
        // (Redis): o aviso de logout chega a uma instância só.
        services.AddDistributedMemoryCache();
        services.TryAddSingleton(TimeProvider.System);
        services.AddSingleton<SessionRevocations>();

        services.AddAuthentication(options =>
            {
                options.DefaultScheme = CookieAuthenticationDefaults.AuthenticationScheme;
                options.DefaultChallengeScheme = OpenIdConnectDefaults.AuthenticationScheme;
            })
            .AddCookie(options =>
            {
                // O prefixo obriga Secure, HttpOnly e Path=/ e proíbe Domain: o cookie não vaza para
                // subdomínios nem pode ser plantado por JavaScript.
                options.Cookie.Name = CookieName;
                options.Cookie.HttpOnly = true;
                options.Cookie.SecurePolicy = CookieSecurePolicy.Always;
                // Lax, e não Strict: a volta do Keycloak é uma navegação vinda de outro site e,
                // com Strict, o cookie recém-criado não iria na requisição seguinte. A proteção
                // contra CSRF fica com o cabeçalho X-CSRF.
                options.Cookie.SameSite = SameSiteMode.Lax;
                // Acompanha o tempo ocioso da sessão no Keycloak (30 min).
                options.ExpireTimeSpan = TimeSpan.FromMinutes(30);
                options.SlidingExpiration = true;
                options.Events.OnSigningOut = context => context.HttpContext.RevokeRefreshTokenAsync();

                // Sessão encerrada no Keycloak (back-channel logout): o cookie deixa de valer já na
                // próxima requisição, em vez de esperar o access token vencer.
                options.Events.OnValidatePrincipal = async context =>
                {
                    var revocations = context.HttpContext.RequestServices.GetRequiredService<SessionRevocations>();
                    if (context.Principal is null
                        || !await revocations.IsRevokedAsync(context.Principal, context.Properties.IssuedUtc, context.HttpContext.RequestAborted))
                        return;

                    context.RejectPrincipal();
                    // Apaga o cookie direto: SignOutAsync tentaria revogar um refresh token que o
                    // Keycloak já descartou.
                    context.Options.CookieManager.DeleteCookie(
                        context.HttpContext, context.Options.Cookie.Name!, context.Options.Cookie.Build(context.HttpContext));
                };
            })
            .AddOpenIdConnect();

        services.AddOptions<OpenIdConnectOptions>(OpenIdConnectDefaults.AuthenticationScheme)
            .Configure<IOptions<OidcSettings>>((oidc, settings) =>
            {
                var s = settings.Value;

                oidc.Authority = s.Authority;
                if (!string.IsNullOrWhiteSpace(s.MetadataAddress))
                    oidc.MetadataAddress = s.MetadataAddress;
                oidc.RequireHttpsMetadata = s.RequireHttpsMetadata;
                oidc.ClientId = s.ClientId;
                oidc.ClientSecret = s.ClientSecret;

                oidc.ResponseType = OpenIdConnectResponseType.Code;
                oidc.ResponseMode = OpenIdConnectResponseMode.Query;
                oidc.UsePkce = true;

                // Sem offline_access: o refresh token fica preso à sessão SSO, que dá para encerrar.
                oidc.Scope.Clear();
                oidc.Scope.Add(OpenIdConnectScope.OpenId);
                oidc.Scope.Add("profile");

                // Obrigatório para a renovação: os tokens vão para a sessão do cookie.
                oidc.SaveTokens = true;
                oidc.GetClaimsFromUserInfoEndpoint = false;
                oidc.MapInboundClaims = false;
                oidc.TokenValidationParameters.NameClaimType = "preferred_username";
                oidc.TokenValidationParameters.RoleClaimType = SecurityExtensions.RoleClaimType;

                oidc.Events.OnTokenValidated = context =>
                {
                    if (context.Principal?.Identity is ClaimsIdentity identity)
                        RoleClaimsMapper.AddRoles(identity, s.RoleClaimPath);
                    return Task.CompletedTask;
                };

                // Retorno do login que não fecha (state vencido, link reaproveitado, acesso negado
                // no Keycloak): volta para a entrada com aviso, em vez de uma página de erro 500.
                oidc.Events.OnRemoteFailure = context =>
                {
                    context.HttpContext.RequestServices.GetRequiredService<ILoggerFactory>()
                        .CreateLogger("LivreWatt.ApiGateway.Bff")
                        .LogWarning(context.Failure, "Retorno do login recusado.");
                    context.Response.Redirect("/?acesso=falhou");
                    context.HandleResponse();
                    return Task.CompletedTask;
                };

                oidc.Events.OnRedirectToIdentityProvider = context =>
                {
                    if (BffPaths.IsAjax(context.Request.Path))
                    {
                        context.Response.StatusCode = StatusCodes.Status401Unauthorized;
                        context.HandleResponse();
                    }
                    return Task.CompletedTask;
                };
            });

        services.AddOpenIdConnectAccessTokenManagement();
        services.AddAuthorization();

        return services;
    }
}
