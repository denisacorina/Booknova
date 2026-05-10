using Booknova.Application.Common.Interfaces;
using Booknova.SharedKernel;
using Microsoft.EntityFrameworkCore;

namespace Booknova.Infrastructure.Persistence.Repositories;

public abstract class BaseRepository<T>(AppDbContext db) : IRepository<T>
    where T : BaseEntity
{
    protected readonly AppDbContext Db = db;

    public async Task<T?> GetByIdAsync(Guid id, CancellationToken ct = default) =>
        await Db.Set<T>().FindAsync([id], ct);

    public async Task AddAsync(T entity, CancellationToken ct = default) =>
        await Db.Set<T>().AddAsync(entity, ct);

    public void Update(T entity) => Db.Set<T>().Update(entity);

    public void Delete(T entity) => Db.Set<T>().Remove(entity);
}
