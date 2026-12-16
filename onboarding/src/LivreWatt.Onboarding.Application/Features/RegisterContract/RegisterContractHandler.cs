using LivreWatt.Onboarding.Application.Abstractions;
using LivreWatt.Onboarding.Domain.Aggregates.ContractAggregate;
using LivreWatt.Onboarding.Domain.Exceptions;
using LivreWatt.Onboarding.Domain.UnitOfWork;

namespace LivreWatt.Onboarding.Application.Features.RegisterContract;

public sealed class RegisterContractHandler(IContractRepository repository, IUnitOfWork unitOfWork)
    : ICommandHandler<RegisterContractCommand, Guid>
{
    public async Task<Guid> Handle(RegisterContractCommand command, CancellationToken ct = default)
    {
        // As regras do próprio contrato (datas, volume, preço) são validadas pelo agregado.
        var contract = Contract.Create(
            command.ConsumerUnitCode,
            command.StartDate,
            command.EndDate,
            command.ContractedAverageMw,
            command.PricePerMwh);

        // Uma unidade tem um contrato vigente por vez. Essa regra depende dos outros
        // contratos, que só o banco conhece, então é conferida aqui e não no agregado.
        if (await repository.HasOverlappingAsync(
                contract.ConsumerUnitCode, contract.StartDate, contract.EndDate, ct))
            throw new DomainException(
                "Já existe um contrato vigente para esta unidade consumidora no período informado.");

        repository.Add(contract);
        await unitOfWork.SaveChangesAsync(ct);

        return contract.Id;
    }
}
