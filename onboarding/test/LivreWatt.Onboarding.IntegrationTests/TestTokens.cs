using System.Security.Cryptography;
using LivreWatt.BuildingBlocks.Security;
using Microsoft.IdentityModel.JsonWebTokens;
using Microsoft.IdentityModel.Tokens;

namespace LivreWatt.Onboarding.IntegrationTests;

// Emite access tokens com o mesmo formato dos do Keycloak (realm_access.roles, aud, iss, sub),
// assinados com uma chave RSA criada para a execução dos testes. A API valida esses tokens
// com o JwtBearer de verdade; só a origem da chave pública muda. Assim o CI não depende
// de um provedor de identidade rodando.
public sealed class TestTokens
{
    public const string Issuer = "https://identity.test.livrewatt.local/realms/livrewatt";
    public const string Audience = "livrewatt-api";

    public RsaSecurityKey SigningKey { get; } = new(RSA.Create(2048)) { KeyId = "livrewatt-test-key" };

    // role null: token válido sem perfil nenhum.
    public string Create(
        string? role,
        string? audience = Audience,
        string issuer = Issuer,
        DateTime? expires = null,
        SigningCredentials? signingCredentials = null,
        IDictionary<string, object>? extraClaims = null,
        bool unsigned = false)
    {
        var now = DateTime.UtcNow;
        var expiresAt = expires ?? now.AddHours(8);
        var issuedAt = expiresAt < now ? expiresAt.AddMinutes(-10) : now;

        var claims = new Dictionary<string, object>
        {
            ["sub"] = Guid.NewGuid().ToString(),
            ["preferred_username"] = role ?? "sem-perfil"
        };

        if (role is not null)
            claims["realm_access"] = new Dictionary<string, object> { ["roles"] = new[] { role } };

        if (extraClaims is not null)
            foreach (var (name, value) in extraClaims)
                claims[name] = value;

        var descriptor = new SecurityTokenDescriptor
        {
            Issuer = issuer,
            Audience = audience,
            Claims = claims,
            IssuedAt = issuedAt,
            NotBefore = issuedAt,
            Expires = expiresAt,
            SigningCredentials = unsigned
                ? null
                : signingCredentials ?? new SigningCredentials(SigningKey, SecurityAlgorithms.RsaSha256)
        };

        return new JsonWebTokenHandler().CreateToken(descriptor);
    }

    public string For(string role) => Create(role);

    public static IReadOnlyList<string> AllRoles { get; } =
        [LivreWattRoles.Leitura, LivreWattRoles.Operador, LivreWattRoles.Gestor];
}
