using LivreWatt.Onboarding.Domain;
using LivreWatt.Onboarding.Domain.Request;

namespace LivreWatt.Onboarding.Application.Features.RequestMigration;

public sealed class RequestMigrationHandler(
    IMigrationRequestRepository repository,
    IUnitOfWork unitOfWork,
    TimeProvider clock)
{
    public async Task<Guid> Handle(RequestMigrationCommand command, CancellationToken ct = default)
    {
        var today = DateOnly.FromDateTime(clock.GetLocalNow().DateTime);
        var request = MigrationRequest.Create(command.ConsumerUnitCode, command.MigrationDate, today);

        if (await repository.ExistsForUnitAsync(request.ConsumerUnitCode, ct))
            throw new DomainException("Já existe um pedido de migração para esta unidade consumidora.");

        repository.Add(request);
        await unitOfWork.SaveChangesAsync(ct);

        return request.Id;
    }
}
