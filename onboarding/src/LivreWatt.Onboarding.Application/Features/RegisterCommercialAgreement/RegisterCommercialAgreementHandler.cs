using LivreWatt.Onboarding.Application.Abstractions;
using LivreWatt.Onboarding.Domain.Aggregates.CommercialAgreementAggregate;
using LivreWatt.Onboarding.Domain.Exceptions;
using LivreWatt.Onboarding.Domain.UnitOfWork;

namespace LivreWatt.Onboarding.Application.Features.RegisterCommercialAgreement;

public sealed class RegisterCommercialAgreementHandler(
    ICommercialAgreementRepository repository,
    IUnitOfWork unitOfWork,
    ICurrentUser currentUser)
    : ICommandHandler<RegisterCommercialAgreementCommand, Guid>
{
    public async Task<Guid> Handle(RegisterCommercialAgreementCommand command, CancellationToken ct = default)
    {
        // As regras do próprio acordo (datas, volume, preço) são validadas pelo agregado.
        var agreement = CommercialAgreement.Create(
            command.ConsumerUnitCode,
            command.StartDate,
            command.EndDate,
            command.ContractedAverageMw,
            command.PricePerMwh,
            currentUser.Actor);

        // Uma unidade tem um acordo comercial vigente por vez. Essa regra depende dos outros
        // acordos, que só o banco conhece, então é conferida aqui e não no agregado.
        if (await repository.HasOverlappingAsync(
                agreement.ConsumerUnitCode, agreement.StartDate, agreement.EndDate, ct))
            throw new DomainException(
                "Já existe um acordo comercial vigente para esta unidade consumidora no período informado.");

        repository.Add(agreement);
        await unitOfWork.SaveChangesAsync(ct);

        return agreement.Id;
    }
}
