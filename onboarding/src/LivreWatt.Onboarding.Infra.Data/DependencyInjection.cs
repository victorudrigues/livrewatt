using LivreWatt.Onboarding.Domain;
using LivreWatt.Onboarding.Domain.Request;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;

namespace LivreWatt.Onboarding.Infra.Data;

public static class DependencyInjection
{
    public static IServiceCollection AddInfraData(this IServiceCollection services, string connectionString)
    {
        services.AddDbContext<OnboardingDbContext>(o => o.UseSqlServer(connectionString));
        services.AddScoped<IMigrationRequestRepository, MigrationRequestRepository>();
        services.AddScoped<IProcessedMessageRepository, ProcessedMessageRepository>();
        services.AddScoped<IUnitOfWork, UnitOfWork>();
        return services;
    }
}
