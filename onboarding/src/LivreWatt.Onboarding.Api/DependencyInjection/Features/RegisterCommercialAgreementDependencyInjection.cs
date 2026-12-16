using LivreWatt.Onboarding.Application.Abstractions;
using LivreWatt.Onboarding.Application.Features.RegisterCommercialAgreement;

namespace LivreWatt.Onboarding.Api.DependencyInjection.Features;

public static class RegisterCommercialAgreementDependencyInjection
{
    public static IServiceCollection AddRegisterCommercialAgreement(this IServiceCollection services)
    {
        // Quem recebe o cadastro do acordo comercial (POST /commercial-agreements).
        services.AddScoped<ICommandHandler<RegisterCommercialAgreementCommand, Guid>, RegisterCommercialAgreementHandler>();

        return services;
    }
}
