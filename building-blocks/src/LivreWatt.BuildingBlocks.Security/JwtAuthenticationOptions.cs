using System.ComponentModel.DataAnnotations;

namespace LivreWatt.BuildingBlocks.Security;

// Seção "Authentication" do appsettings. Só identificadores públicos: emissor, audiência
// e onde ficam os perfis no token. Nenhum segredo, porque a API só valida tokens
// com a chave pública que o provedor publica.
public sealed class JwtAuthenticationOptions
{
    public const string SectionName = "Authentication";

    // Endereço do emissor (iss). O JwtBearer busca nele a descoberta OIDC e as chaves públicas.
    [Required]
    public string Authority { get; set; } = string.Empty;

    // Opcional. Dentro do Docker o emissor público (localhost:8080) não é alcançável pelo
    // container; a descoberta e as chaves vêm pelo nome interno, e o iss continua conferido
    // contra o emissor que a própria descoberta declara.
    public string? MetadataAddress { get; set; }

    // Valor que o token precisa ter em aud.
    [Required]
    public string Audience { get; set; } = string.Empty;

    // Só pode ser false em desenvolvimento, com o Keycloak em http://localhost.
    public bool RequireHttpsMetadata { get; set; } = true;

    // Caminho dos perfis no token. Keycloak: realm_access.roles. Entra ID: roles.
    [Required]
    public string RoleClaimPath { get; set; } = "realm_access.roles";
}
