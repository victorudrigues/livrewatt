namespace LivreWatt.Onboarding.IntegrationTests;

// O fluxo é assíncrono (Outbox -> RabbitMQ -> consumidor), então o teste espera
// a condição ficar verdadeira em vez de dormir um tempo fixo.
public static class Wait
{
    public static async Task UntilAsync(
        Func<Task<bool>> condition, string expectation, int timeoutSeconds = 30)
    {
        var deadline = DateTime.UtcNow.AddSeconds(timeoutSeconds);

        while (DateTime.UtcNow < deadline)
        {
            if (await condition())
                return;

            await Task.Delay(250);
        }

        throw new TimeoutException($"Tempo esgotado ({timeoutSeconds}s) esperando: {expectation}");
    }

    public static Task UntilAsync(Func<bool> condition, string expectation, int timeoutSeconds = 30)
        => UntilAsync(() => Task.FromResult(condition()), expectation, timeoutSeconds);
}
