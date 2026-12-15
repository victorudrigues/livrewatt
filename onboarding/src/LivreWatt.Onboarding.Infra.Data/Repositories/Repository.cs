using LivreWatt.Onboarding.Domain;
using Microsoft.EntityFrameworkCore;

namespace LivreWatt.Onboarding.Infra.Data.Repositories;

public abstract class Repository<T>(DbContext db) : IRepository<T> where T : class
{
    protected DbSet<T> Set => db.Set<T>();

    public virtual async Task<T?> GetByIdAsync(Guid id, CancellationToken ct = default)
        => await Set.FindAsync([id], ct);

    public virtual void Add(T entity) => Set.Add(entity);
}
