using Microsoft.AspNetCore.DataProtection;
using Microsoft.AspNetCore.Hosting;
using Microsoft.AspNetCore.Mvc.Testing;
using Microsoft.Extensions.DependencyInjection;

namespace LivreWatt.ApiGateway.Tests;

public sealed class DataProtectionTests : IDisposable
{
    private readonly DirectoryInfo _keys = Directory.CreateTempSubdirectory("livrewatt-keys-");

    // Cada fábrica é um processo novo do gateway: o que importa é a segunda abrir o que a primeira cifrou.
    private WebApplicationFactory<Program> Instance() => new GatewayFactory()
        .WithWebHostBuilder(builder => builder.UseSetting("DataProtection:KeysPath", _keys.FullName));

    [Fact]
    public void Chaves_persistidas_sobrevivem_ao_restart_do_gateway()
    {
        string protegido;
        using (var antes = Instance())
            protegido = Protector(antes.Services).Protect("sessao");

        Assert.NotEmpty(_keys.GetFiles("key-*.xml"));

        using var depois = Instance();
        Assert.Equal("sessao", Protector(depois.Services).Unprotect(protegido));
    }

    private static IDataProtector Protector(IServiceProvider services)
        => services.GetRequiredService<IDataProtectionProvider>().CreateProtector("teste");

    public void Dispose() => _keys.Delete(recursive: true);
}
