using System.Text.Json;
using Microsoft.AspNetCore.Authentication.OpenIdConnect;
using Microsoft.Extensions.Options;
using Microsoft.IdentityModel.JsonWebTokens;
using Microsoft.IdentityModel.Tokens;

namespace LivreWatt.ApiGateway.Bff;

// OpenID Connect Back-Channel Logout 1.0: quando a sessão termina no Keycloak (logout em outro
// cliente, admin derrubando o usuário), ele avisa o gateway por um POST servidor a servidor
// com um logout token assinado. Sem isso, o cookie local continuaria valendo.
public static class BackChannelLogoutEndpoint
{
    private const string LogoutEvent = "http://schemas.openid.net/event/backchannel-logout";

    public static IEndpointRouteBuilder MapBackChannelLogout(this IEndpointRouteBuilder app)
    {
        app.MapPost(BffPaths.BackChannelLogout, HandleAsync).AllowAnonymous();
        return app;
    }

    private static async Task<IResult> HandleAsync(
        HttpContext context,
        IOptionsMonitor<OpenIdConnectOptions> oidcOptions,
        SessionRevocations revocations,
        ILoggerFactory loggers)
    {
        var ct = context.RequestAborted;
        var logger = loggers.CreateLogger("LivreWatt.ApiGateway.Bff");

        // A especificação pede no-store: uma resposta em cache atrapalharia o próximo logout.
        context.Response.Headers.CacheControl = "no-store";

        if (!context.Request.HasFormContentType)
            return Results.BadRequest();

        var form = await context.Request.ReadFormAsync(ct);
        var token = form["logout_token"].ToString();
        if (string.IsNullOrEmpty(token))
            return Results.BadRequest();

        var oidc = oidcOptions.Get(OpenIdConnectDefaults.AuthenticationScheme);
        var configuration = await oidc.ConfigurationManager!.GetConfigurationAsync(ct);

        // Mesmas conferências de um ID token: assinatura do realm, emissor, audiência (este
        // cliente) e validade. alg "none" e troca de algoritmo ficam de fora.
        var result = await new JsonWebTokenHandler().ValidateTokenAsync(token, new TokenValidationParameters
        {
            ValidIssuer = configuration.Issuer,
            ValidAudience = oidc.ClientId,
            IssuerSigningKeys = configuration.SigningKeys,
            ValidAlgorithms = [SecurityAlgorithms.RsaSha256],
            RequireSignedTokens = true,
            RequireExpirationTime = true,
            ValidateLifetime = true,
            ClockSkew = TimeSpan.FromSeconds(30)
        });

        if (!result.IsValid || result.SecurityToken is not JsonWebToken jwt || !IsLogoutToken(jwt, out var sid, out var sub))
        {
            logger.LogWarning(result.Exception, "Logout token recusado.");
            return Results.BadRequest();
        }

        await revocations.RevokeAsync(sid, sub, ct);
        logger.LogInformation("Sessão encerrada pelo provedor de identidade para o usuário {UserId}.", sub ?? "(só sid)");
        return Results.Ok();
    }

    // Regras próprias do logout token: o evento de logout presente, sid ou sub presente e nonce
    // ausente (é o que impede um ID token de ser aceito no lugar dele).
    private static bool IsLogoutToken(JsonWebToken jwt, out string? sid, out string? sub)
    {
        using var payload = JsonDocument.Parse(Base64UrlEncoder.DecodeBytes(jwt.EncodedPayload));
        var root = payload.RootElement;

        sid = root.TryGetProperty("sid", out var s) && s.ValueKind == JsonValueKind.String ? s.GetString() : null;
        sub = root.TryGetProperty("sub", out var u) && u.ValueKind == JsonValueKind.String ? u.GetString() : null;

        return root.TryGetProperty("events", out var events)
            && events.ValueKind == JsonValueKind.Object
            && events.TryGetProperty(LogoutEvent, out _)
            && !root.TryGetProperty("nonce", out _)
            && (!string.IsNullOrEmpty(sid) || !string.IsNullOrEmpty(sub));
    }
}
