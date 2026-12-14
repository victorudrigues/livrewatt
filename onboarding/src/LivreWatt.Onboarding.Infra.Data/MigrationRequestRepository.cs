using LivreWatt.Onboarding.Domain.Request;

namespace LivreWatt.Onboarding.Infra.Data;

public sealed class MigrationRequestRepository(OnboardingDbContext db)
    : Repository<MigrationRequest>(db), IMigrationRequestRepository
{
}
