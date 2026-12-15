using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Design;

namespace LivreWatt.Onboarding.Infra.Data.Context;

// Usada só pelas ferramentas do EF (dotnet ef migrations / database update).
// Com ela, o dotnet ef não precisa subir a Api inteira, então não exige as
// user-secrets do RabbitMQ nem o resto da configuração de execução.
// Em tempo de execução ela não é usada: a Api monta o contexto em AddDatabase.
public sealed class OnboardingDbContextFactory : IDesignTimeDbContextFactory<OnboardingDbContext>
{
    // Banco local de desenvolvimento, com autenticação do Windows (sem senha no código).
    private const string LocalConnection =
        @"Server=.\SQLEXPRESS;Database=Onboarding;Trusted_Connection=True;TrustServerCertificate=True";

    public OnboardingDbContext CreateDbContext(string[] args)
    {
        // Para outro banco (CI, homologação), defina a variável de ambiente
        // ConnectionStrings__Sql antes de rodar o dotnet ef.
        var connection = Environment.GetEnvironmentVariable("ConnectionStrings__Sql")
            ?? LocalConnection;

        var options = new DbContextOptionsBuilder<OnboardingDbContext>()
            .UseSqlServer(connection)
            .Options;

        return new OnboardingDbContext(options);
    }
}
