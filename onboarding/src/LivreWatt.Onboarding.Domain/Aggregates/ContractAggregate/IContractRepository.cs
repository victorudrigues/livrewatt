namespace LivreWatt.Onboarding.Domain.Aggregates.ContractAggregate;

public interface IContractRepository : IRepository<Contract>
{
    // Há contrato da unidade cujo período se sobrepõe ao informado? Os extremos contam:
    // um contrato que termina num dia conflita com outro que começa nesse mesmo dia.
    Task<bool> HasOverlappingAsync(
        string consumerUnitCode, DateOnly startDate, DateOnly endDate, CancellationToken ct = default);
}
