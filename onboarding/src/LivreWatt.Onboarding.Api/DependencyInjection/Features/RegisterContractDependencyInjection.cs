using LivreWatt.Onboarding.Application.Abstractions;
using LivreWatt.Onboarding.Application.Features.RegisterContract;

namespace LivreWatt.Onboarding.Api.DependencyInjection.Features;

public static class RegisterContractDependencyInjection
{
    public static IServiceCollection AddRegisterContract(this IServiceCollection services)
    {
        // Quem recebe o cadastro do contrato (POST /contracts).
        services.AddScoped<ICommandHandler<RegisterContractCommand, Guid>, RegisterContractHandler>();

        return services;
    }
}
