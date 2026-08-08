using Booknova.Application.Common.Interfaces;
using Booknova.Domain.Services;
using Microsoft.EntityFrameworkCore;

namespace Booknova.Infrastructure.Persistence.Repositories;

public class EmployeeServiceOfferRepository(AppDbContext db) : BaseRepository<EmployeeServiceOffer>(db), IEmployeeServiceOfferRepository
{
    public async Task<IList<EmployeeServiceOffer>> GetOffersForSalonAsync(Guid salonId, Guid? serviceId = null, CancellationToken ct = default)
    {
        var q = Db.EmployeeServiceOffers.AsQueryable().Where(o => o.SalonId == salonId && o.Active);
        if (serviceId.HasValue) q = q.Where(o => o.ServiceId == serviceId.Value);
        return await q.OrderBy(o => o.EffectivePrice).ToListAsync(ct);
    }

    public async Task<IList<Domain.Salons.Salon>> GetSalonsWithServiceAsync(Guid serviceId, CancellationToken ct = default)
    {
        var salonIds = await Db.EmployeeServiceOffers
            .Where(o => o.ServiceId == serviceId && o.Active)
            .Select(o => o.SalonId)
            .Distinct()
            .ToListAsync(ct);

        return await Db.Salons.Where(s => salonIds.Contains(s.Id) && s.IsActive).ToListAsync(ct);
    }
}
