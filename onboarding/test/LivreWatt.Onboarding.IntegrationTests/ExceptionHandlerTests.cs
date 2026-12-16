using LivreWatt.Onboarding.Api;
using LivreWatt.Onboarding.Domain.Exceptions;
using Microsoft.AspNetCore.Diagnostics;
using Microsoft.AspNetCore.Http;
using Microsoft.Extensions.DependencyInjection;

namespace LivreWatt.Onboarding.IntegrationTests;

// Testam só a tradução de exceção em status HTTP, sem banco e sem containers.
// O 409 não dá para provocar de forma estável com duas chamadas HTTP (depende de timing),
// então o conflito em si é provado no teste de concorrência, e aqui o mapeamento para 409.
public sealed class ExceptionHandlerTests
{
    private static DefaultHttpContext NewContext()
    {
        var context = new DefaultHttpContext
        {
            RequestServices = new ServiceCollection().AddLogging().BuildServiceProvider()
        };
        context.Response.Body = new MemoryStream();

        return context;
    }

    [Fact]
    public async Task Conflito_de_concorrencia_vira_409()
    {
        var context = NewContext();

        var handled = await new ConcurrencyConflictExceptionHandler()
            .TryHandleAsync(context, new ConcurrencyConflictException("alterado"), CancellationToken.None);

        Assert.True(handled);
        Assert.Equal(StatusCodes.Status409Conflict, context.Response.StatusCode);
    }

    [Fact]
    public async Task Registro_inexistente_vira_404()
    {
        var context = NewContext();

        var handled = await new NotFoundExceptionHandler()
            .TryHandleAsync(context, new NotFoundException("não achei"), CancellationToken.None);

        Assert.True(handled);
        Assert.Equal(StatusCodes.Status404NotFound, context.Response.StatusCode);
    }

    [Fact]
    public async Task Cada_handler_ignora_o_que_nao_e_dele_para_o_proximo_tratar()
    {
        IExceptionHandler[] handlers =
            [new DomainExceptionHandler(), new NotFoundExceptionHandler(), new ConcurrencyConflictExceptionHandler()];

        foreach (var handler in handlers)
        {
            var handled = await handler.TryHandleAsync(
                NewContext(), new InvalidOperationException("outra coisa"), CancellationToken.None);

            Assert.False(handled);
        }
    }
}
