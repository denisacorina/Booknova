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

    public async Task<IList<Client>> GetByEmployeeBookingsAsync(Guid employeeId, CancellationToken ct = default)
    {
        var clientIds = await Db.Bookings
            .Where(b => b.EmployeeId == employeeId)
            .Select(b => b.ClientId)
            .Distinct()
            .ToListAsync(ct);

        return await Db.Clients
            .Where(c => clientIds.Contains(c.Id))
            .OrderBy(c => c.LastName)
            .ThenBy(c => c.FirstName)
            .ToListAsync(ct);
    }

    public async Task<IList<Client>> SearchAsync(string query, CancellationToken ct = default)
    {
        var lower = query.Trim().ToLowerInvariant();
        var pattern = $"%{lower}%";
        return await Db.Clients
            .Where(c => EF.Functions.Like(c.FirstName.ToLower(), pattern)
                     || EF.Functions.Like(c.LastName.ToLower(), pattern)
                     || (c.Email != null && EF.Functions.Like(c.Email.Value.ToLower(), pattern))
                     || (c.Phone != null && EF.Functions.Like(c.Phone.Value.ToLower(), pattern)))
            .Take(50)
            .ToListAsync(ct);
    }

    public async Task<Client?> GetByEmailAsync(string email, CancellationToken ct = default) =>
        await Db.Clients
            .FirstOrDefaultAsync(c => c.Email != null && c.Email.Value == email.ToLowerInvariant(), ct);

    public async Task<Client?> GetByIdWithDetailsAsync(Guid id, CancellationToken ct = default) =>
        await Db.Clients
            .Include(c => c.Notes)
            .Include(c => c.Preferences)
            .FirstOrDefaultAsync(c => c.Id == id, ct);

    public void AddNote(ClientNote note) => Db.ClientNotes.Add(note);

    public void AddPreference(ClientPreference preference) => Db.ClientPreferences.Add(preference);
}
