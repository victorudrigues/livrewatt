using System.Globalization;
using System.Security.Claims;
using Microsoft.Extensions.Caching.Distributed;

namespace LivreWatt.ApiGateway.Bff;

// Sessões que o provedor de identidade mandou encerrar (back-channel logout). O cookie é
// autossuficiente, então não dá para apagá-lo do servidor: em vez disso, cada requisição
// confere se a sessão dele está nesta lista.
public sealed class SessionRevocations(IDistributedCache cache, TimeProvider clock, IConfiguration configuration)
{
    private const string Prefix = "livrewatt:sessao-encerrada:";

    // Basta guardar pelo tempo máximo de uma sessão no Keycloak (ssoSessionMaxLifespan): depois
    // disso a renovação do token já falharia de qualquer jeito.
    private TimeSpan Retention => configuration.GetValue("Bff:SessionRevocationRetention", TimeSpan.FromHours(10));

    public async Task RevokeAsync(string? sid, string? sub, CancellationToken ct)
    {
        var now = clock.GetUtcNow().ToUnixTimeSeconds().ToString(CultureInfo.InvariantCulture);
        var entry = new DistributedCacheEntryOptions { AbsoluteExpirationRelativeToNow = Retention };

        // Com sid, cai só aquela sessão. Só com sub, caem todas as sessões do usuário abertas até agora.
        if (!string.IsNullOrEmpty(sid))
            await cache.SetStringAsync(Prefix + "sid:" + sid, now, entry, ct);
        else if (!string.IsNullOrEmpty(sub))
            await cache.SetStringAsync(Prefix + "sub:" + sub, now, entry, ct);
    }

    public async Task<bool> IsRevokedAsync(ClaimsPrincipal user, DateTimeOffset? issuedUtc, CancellationToken ct)
    {
        var sid = user.FindFirstValue("sid");
        if (!string.IsNullOrEmpty(sid) && await cache.GetStringAsync(Prefix + "sid:" + sid, ct) is not null)
            return true;

        var sub = user.FindFirstValue("sub");
        if (string.IsNullOrEmpty(sub) || await cache.GetStringAsync(Prefix + "sub:" + sub, ct) is not { } revokedAt)
            return false;

        // Sem data de emissão não dá para provar que a sessão é posterior ao encerramento.
        return issuedUtc is null
            || issuedUtc.Value.ToUnixTimeSeconds() <= long.Parse(revokedAt, CultureInfo.InvariantCulture);
    }
}
