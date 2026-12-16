namespace LivreWatt.Onboarding.Domain.Exceptions;

// O registro pedido não existe. A API traduz para 404, em um só lugar.
public sealed class NotFoundException(string message) : Exception(message);
