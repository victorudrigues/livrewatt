using System.Security.Claims;
using System.Text.Json;

namespace LivreWatt.BuildingBlocks.Security;

// Traduz os perfis do formato do provedor para claims de role do .NET.
// É o único ponto do código que conhece o formato do token: o resto só enxerga
// User.IsInRole("operador"). Trocar de provedor é trocar o RoleClaimPath.
public static class RoleClaimsMapper
{
    // Caminho com um nível ("roles"): a claim já é uma lista, que chega como várias claims.
    // Caminho com mais níveis ("realm_access.roles"): a primeira claim é um objeto JSON
    // e o resto do caminho é navegado dentro dele.
    public static void AddRoles(ClaimsIdentity identity, string roleClaimPath)
    {
        var segments = roleClaimPath.Split('.', StringSplitOptions.RemoveEmptyEntries | StringSplitOptions.TrimEntries);
        if (segments.Length == 0)
            return;

        // ToArray antes do foreach: adicionar claims enquanto FindAll ainda está lendo
        // a mesma lista lança InvalidOperationException.
        var roles = segments.Length == 1
            ? identity.FindAll(segments[0]).Select(claim => claim.Value).ToArray()
            : ReadNested(identity.FindFirst(segments[0])?.Value, segments[1..]);

        foreach (var role in roles.Where(r => !string.IsNullOrWhiteSpace(r)).Distinct(StringComparer.Ordinal).ToArray())
        {
            if (!identity.HasClaim(identity.RoleClaimType, role))
                identity.AddClaim(new Claim(identity.RoleClaimType, role));
        }
    }

    // Claim ausente, JSON inválido ou caminho que não leva a uma lista de textos: nenhum perfil.
    // Sem perfil, as políticas negam (403). Falhar fechado é o comportamento seguro.
    private static string[] ReadNested(string? json, string[] path)
    {
        if (string.IsNullOrWhiteSpace(json))
            return [];

        try
        {
            using var document = JsonDocument.Parse(json);
            var element = document.RootElement;

            foreach (var segment in path)
            {
                if (element.ValueKind != JsonValueKind.Object || !element.TryGetProperty(segment, out element))
                    return [];
            }

            if (element.ValueKind != JsonValueKind.Array)
                return [];

            return element.EnumerateArray()
                .Where(item => item.ValueKind == JsonValueKind.String)
                .Select(item => item.GetString()!)
                .ToArray();
        }
        catch (JsonException)
        {
            return [];
        }
    }
}
