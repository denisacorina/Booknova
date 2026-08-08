using Booknova.Domain.Notifications;

namespace Booknova.Infrastructure.Persistence.Repositories;

public class NotificationRepository(AppDbContext db) : BaseRepository<Notification>(db);
