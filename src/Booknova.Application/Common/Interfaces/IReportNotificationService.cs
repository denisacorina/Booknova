namespace Booknova.Application.Common.Interfaces;

public interface IReportNotificationService
{
    Task SendDailyReportAsync(DailyReportNotification notification, CancellationToken ct = default);
}
