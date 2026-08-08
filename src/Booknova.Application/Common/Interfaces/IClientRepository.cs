using Booknova.Domain.Clients;

namespace Booknova.Application.Common.Interfaces;

public interface IClientRepository : IRepository<Client>
{
    Task<IList<Client>> GetListAsync(CancellationToken ct = default);
    Task<IList<Client>> GetByEmployeeBookingsAsync(Guid employeeId, CancellationToken ct = default);
    Task<IList<Client>> SearchAsync(string query, CancellationToken ct = default);
    Task<Client?> GetByEmailAsync(string email, CancellationToken ct = default);
    Task<Client?> GetByIdWithDetailsAsync(Guid id, CancellationToken ct = default);
    void AddNote(ClientNote note);
    void AddPreference(ClientPreference preference);
}
