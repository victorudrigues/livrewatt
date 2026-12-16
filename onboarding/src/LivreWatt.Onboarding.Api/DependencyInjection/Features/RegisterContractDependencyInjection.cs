using LivreWatt.Onboarding.Application.Features.RegisterContract;

namespace LivreWatt.Onboarding.Api.DependencyInjection.Features;

public static class RegisterContractDependencyInjection
{
    public static IServiceCollection AddRegisterContract(this IServiceCollection services)
    {
        // Quem recebe o cadastro do contrato (POST /contracts).
        services.AddScoped<RegisterContractHandler>();

        return services;
    }
}
