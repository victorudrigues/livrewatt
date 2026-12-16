using LivreWatt.Onboarding.Application.Abstractions;
using LivreWatt.Onboarding.Application.Features.SignMigrationContract;

namespace LivreWatt.Onboarding.Api.DependencyInjection.Features;

public static class SignMigrationContractDependencyInjection
{
    public static IServiceCollection AddSignMigrationContract(this IServiceCollection services)
    {
        services.AddScoped<ICommandHandler<SignMigrationContractCommand>, SignMigrationContractHandler>();

        return services;
    }
}
