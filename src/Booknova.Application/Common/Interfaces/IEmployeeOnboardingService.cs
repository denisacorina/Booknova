namespace Booknova.Application.Common.Interfaces;

public interface IEmployeeOnboardingService
{
    Task SendEmployeeOnboardingInviteAsync(
        string email,
        string employeeName,
        string salonName,
        CancellationToken ct = default);
}
