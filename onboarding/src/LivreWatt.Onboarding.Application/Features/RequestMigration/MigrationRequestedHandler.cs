using LivreWatt.Onboarding.Domain.Inbox;
using LivreWatt.Onboarding.Domain.UnitOfWork;
using LivreWatt.Onboarding.IntegrationEvents;
using Microsoft.Extensions.Logging;
using Rebus.Handlers;

namespace LivreWatt.Onboarding.Application.Features.RequestMigration;

// Consumidor do evento. A fila entrega "pelo menos uma vez", então a mesma mensagem
// pode chegar duas vezes. O Id do pedido serve de chave: se já foi tratado, ignora.
public sealed class MigrationRequestedHandler(
    IProcessedMessageRepository processed,
    IUnitOfWork unitOfWork,
    TimeProvider clock,
    ILogger<MigrationRequestedHandler> logger) : IHandleMessages<MigrationRequested>
{
    public async Task Handle(MigrationRequested message)
    {
        if (await processed.ExistsAsync(message.MigrationId))
        {
            logger.LogInformation(
                "Evento do pedido {MigrationId} já foi processado; ignorado.", message.MigrationId);
            return;
        }

        // O efeito de negócio entra aqui, antes de salvar. Por enquanto só registramos o recebimento.
        logger.LogInformation(
            "Pedido de migração {MigrationId} da unidade {ConsumerUnitCode} recebido.",
            message.MigrationId, message.ConsumerUnitCode);

        processed.Add(message.MigrationId, clock.GetUtcNow());
        await unitOfWork.SaveChangesAsync();
    }
}
