using LivreWatt.Onboarding.Api.DependencyInjection.Features;
using LivreWatt.Onboarding.Domain.Aggregates.CommercialAgreementAggregate;
using LivreWatt.Onboarding.Domain.Aggregates.MigrationRequestAggregate;
using LivreWatt.Onboarding.Domain.Inbox;
using LivreWatt.Onboarding.Domain.UnitOfWork;
using LivreWatt.Onboarding.Infra.Data.Context;
using LivreWatt.Onboarding.Infra.Data.Inbox;
using LivreWatt.Onboarding.Infra.Data.Repositories;

namespace LivreWatt.Onboarding.Api.Extensions;

// Arquivo intermediário: o Program.cs chama só AddOnboarding, e aqui ficam
// centralizadas todas as injeções.
public static class ServiceCollectionExtensions
{
    public static IServiceCollection AddOnboarding(
        this IServiceCollection services, IConfiguration configuration)
        => services
            .AddDatabase(configuration)
            .AddProviders()
            .AddMessagingBus(configuration)
            .AddRepositories()
            .AddFeatures();

    public static IServiceCollection AddRepositories(this IServiceCollection services)
    {
        services.AddScoped<IMigrationRequestRepository, MigrationRequestRepository>();
        services.AddScoped<ICommercialAgreementRepository, CommercialAgreementRepository>();
        services.AddScoped<IProcessedMessageRepository, ProcessedMessageRepository>();
        services.AddScoped<IUnitOfWork, UnitOfWork>();

        return services;
    }

    // Uma linha por feature. Feature nova entra aqui.
    public static IServiceCollection AddFeatures(this IServiceCollection services)
    {
        services
            .AddRequestMigration()
            .AddRegisterCommercialAgreement()
            .AddGetMigrationRequest()
            .AddListMigrationRequests()
            .AddValidateMigration()
            .AddSignMigrationContract()
            .AddActivateMigration()
            .AddRejectMigration()
            .AddCancelMigration();

        return services;
    }
}
