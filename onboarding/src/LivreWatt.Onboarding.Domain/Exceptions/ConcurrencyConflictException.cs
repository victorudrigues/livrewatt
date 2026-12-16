namespace LivreWatt.Onboarding.Domain.Exceptions;

// Duas operações tentaram mudar o mesmo registro ao mesmo tempo e a segunda perdeu:
// quando ela leu, o registro estava de um jeito, e na hora de gravar já era outro.
// A API traduz para 409. O banco é quem detecta (coluna rowversion), e a camada de
// persistência converte a falha do EF Core para esta exceção, para o resto do código
// não depender do EF.
public sealed class ConcurrencyConflictException(string message, Exception? innerException = null)
    : Exception(message, innerException);
