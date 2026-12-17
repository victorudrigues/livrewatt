using System.ComponentModel.DataAnnotations;

namespace LivreWatt.ApiGateway.Bff;

// Seção "Oidc". O segredo do cliente não fica no appsettings: vem de user-secrets em
// desenvolvimento e de variável de ambiente (Oidc__ClientSecret) no container.
public sealed class OidcSettings
{
    public const string SectionName = "Oidc";

    // Emissor público, o mesmo que o navegador vê e que vai no iss dos tokens.
    [Required]
    public string Authority { get; set; } = string.Empty;

    // Opcional. Endereço interno da descoberta OIDC quando o gateway roda numa rede em que o
    // emissor público não resolve (container). O issuer validado continua sendo o público.
    public string? MetadataAddress { get; set; }

    [Required]
    public string ClientId { get; set; } = string.Empty;

    [Required]
    public string ClientSecret { get; set; } = string.Empty;

    public bool RequireHttpsMetadata { get; set; } = true;

    // Onde os perfis chegam no ID token. O realm do Keycloak os publica em "roles".
    public string RoleClaimPath { get; set; } = "roles";
}
