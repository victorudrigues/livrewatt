namespace LivreWatt.Onboarding.Application.Features.ListMigrationRequests;

// Filtro opcional por estado, pelo número (o mesmo que a consulta de um pedido devolve).
public sealed record ListMigrationRequestsQuery(int? StatusId);
