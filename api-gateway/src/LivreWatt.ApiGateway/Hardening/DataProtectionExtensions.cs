using Microsoft.AspNetCore.DataProtection;

namespace LivreWatt.ApiGateway.Hardening;

// O cookie de sessão (com os tokens dentro) e o state/nonce do login são cifrados com as chaves
// do Data Protection. Sem configuração, elas ficam no perfil do usuário dentro do container:
// recriar o container (todo deploy) apaga as chaves e derruba todas as sessões, e duas
// instâncias do gateway não leem os cookies uma da outra.
public static class DataProtectionExtensions
{
    public const string ApplicationName = "livrewatt-gateway";

    public static IServiceCollection AddGatewayDataProtection(this IServiceCollection services, IConfiguration configuration)
    {
        // Nome fixo: instâncias diferentes do gateway leem os cookies umas das outras.
        var dataProtection = services.AddDataProtection().SetApplicationName(ApplicationName);

        // Em produção o diretório precisa estar num volume compartilhado e as chaves protegidas
        // em repouso (certificado ou cofre de chaves), conforme a ADR 0006.
        var keysPath = configuration["DataProtection:KeysPath"];
        if (!string.IsNullOrWhiteSpace(keysPath))
            dataProtection.PersistKeysToFileSystem(new DirectoryInfo(keysPath));

        return services;
    }
}
