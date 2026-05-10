using Booknova.Application.Common.Interfaces;
using Booknova.Domain.Clients;
using Microsoft.EntityFrameworkCore;

namespace Booknova.Infrastructure.Persistence.Repositories;

public class ClientRepository(AppDbContext db)
    : BaseRepository<Client>(db), IClientRepository
{
    public async Task<IList<Client>> GetListAsync(CancellationToken ct = default) =>
        await Db.Clients
            .OrderBy(c => c.LastName)
            .ThenBy(c => c.FirstName)
            .Take(500)
            .ToListAsync(ct);

    public async Task<IList<Client>> SearchAsync(string query, CancellationToken ct = default)
    {
        var lower = query.ToLowerInvariant();
        return await Db.Clients
            .Where(c => c.FirstName.ToLower().Contains(lower)
                     || c.LastName.ToLower().Contains(lower))
            .Take(50)
            .ToListAsync(ct);
    }

    public async Task<Client?> GetByEmailAsync(string email, CancellationToken ct = default) =>
        await Db.Clients
            .FirstOrDefaultAsync(c => c.Email != null && c.Email.Value == email.ToLowerInvariant(), ct);
}
