using LivreWatt.Onboarding.Domain.Exceptions;

namespace LivreWatt.Onboarding.Domain.ConsumerUnits;

// Código da unidade consumidora na distribuidora, compartilhado pelo pedido de migração e pelo
// acordo comercial. O limite fica no domínio para a entrada grande demais virar uma resposta 400
// com mensagem clara, e não um erro de truncamento vindo do banco.
public static class ConsumerUnitCodeRule
{
    public const int MaxLength = 40;

    public static string Normalize(string? code)
    {
        if (string.IsNullOrWhiteSpace(code))
            throw new DomainException("Informe a unidade consumidora.");

        var trimmed = code.Trim();
        if (trimmed.Length > MaxLength)
            throw new DomainException($"O código da unidade consumidora tem no máximo {MaxLength} caracteres.");

        return trimmed;
    }
}
