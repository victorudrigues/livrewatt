namespace LivreWatt.Onboarding.Domain.Aggregates.CommercialAgreementAggregate;

public interface ICommercialAgreementRepository : IRepository<CommercialAgreement>
{
    // Há acordo comercial da unidade cujo período se sobrepõe ao informado? Os extremos contam:
    // um acordo que termina num dia conflita com outro que começa nesse mesmo dia.
    Task<bool> HasOverlappingAsync(
        string consumerUnitCode, DateOnly startDate, DateOnly endDate, CancellationToken ct = default);
}
