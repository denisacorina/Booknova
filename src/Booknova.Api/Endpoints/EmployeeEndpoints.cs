using Booknova.Application.Common.Interfaces;
using Booknova.Application.Employees.Commands.AddEmployeeHoliday;
using Booknova.Application.Employees.Commands.CreateEmployee;
using Booknova.Application.Employees.Commands.CreateEmployeePromotion;
using Booknova.Application.Employees.Commands.DeleteEmployeePromotion;
using Booknova.Application.Employees.Commands.RemoveEmployeeHoliday;
using Booknova.Application.Employees.Commands.SetEmployeeStatus;
using Booknova.Application.Employees.Commands.UpdateEmployee;
using Booknova.Application.Employees.Commands.UpdateEmployeePromotion;
using Booknova.Application.Employees.Commands.UpdateEmployeeSchedule;
using Booknova.Application.Employees.Queries.GetEmployeeHolidays;
using Booknova.Application.Employees.Queries.GetEmployeePromotions;
using Booknova.Application.Employees.Queries.GetEmployees;
using Booknova.Domain.Identity;
using QueryEmployeeDto = Booknova.Application.Employees.Queries.GetEmployees.EmployeeDto;
using MediatR;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Mvc;

namespace Booknova.Api.Endpoints;

public static class EmployeeEndpoints
{
    public static WebApplication MapEmployeeEndpoints(this WebApplication app)
    {
        var group = app.MapGroup("/api/employees")
            .WithTags("Employees")
            .RequireAuthorization();

        group.MapGet("/me", async (
            IEmployeeRepository employeeRepo,
            ICurrentUserService currentUser,
            ICurrentTenantService currentTenant,
            UserManager<AppUser> userManager,
            IUnitOfWork unitOfWork,
            CancellationToken ct) =>
        {
            if (!currentUser.UserId.HasValue) return Results.Unauthorized();
            var userId = currentUser.UserId.Value;

            var slim = await employeeRepo.GetByUserIdAsync(userId, ct);
            if (slim is null)
            {
                // Safe fallback: auto-link only when there is exactly one unlinked employee
                // in the same tenant matching the authenticated user's first/last name.
                var user = await userManager.FindByIdAsync(userId.ToString());
                var tenantId = currentTenant.TenantId;

                if (user is not null && tenantId.HasValue)
                {
                    var first = (user.FirstName ?? string.Empty).Trim();
                    var last = (user.LastName ?? string.Empty).Trim();

                    if (!string.IsNullOrWhiteSpace(first) && !string.IsNullOrWhiteSpace(last))
                    {
                        var candidates = (await employeeRepo.ListAsync(ct))
                            .Where(e => e.TenantId == tenantId.Value
                                     && e.UserId == null
                                     && string.Equals(e.FirstName, first, StringComparison.OrdinalIgnoreCase)
                                     && string.Equals(e.LastName, last, StringComparison.OrdinalIgnoreCase))
                            .Take(2)
                            .ToList();

                        if (candidates.Count == 1)
                        {
                            candidates[0].LinkUser(userId);
                            await unitOfWork.SaveChangesAsync(ct);
                            slim = candidates[0];
                        }
                    }
                }
            }

            if (slim is null) return Results.NotFound();
            var employee = await employeeRepo.GetWithScheduleAsync(slim.Id, ct);
            if (employee is null) return Results.NotFound();
            return Results.Ok(new QueryEmployeeDto(
                employee.Id,
                employee.FullName,
                employee.Specialty ?? "Staff",
                employee.Phone?.Value,
                employee.IsActive,
                employee.Schedules
                    .OrderBy(s => s.Day)
                    .Select(s => new EmployeeScheduleDto(s.Day.ToString(), s.StartsAt.ToString("HH:mm"), s.EndsAt.ToString("HH:mm")))
                    .ToList(),
                employee.Specialty,
                employee.EmployeeType.ToString(),
                employee.Commission.Percentage,
                employee.RequiresAdvancePaymentOverride is null,
                employee.RequiresAdvancePaymentOverride ?? false,
                employee.AdvancePaymentAmount ?? 0));
        })
        .WithName("GetMyEmployee");

        group.MapGet("/", async ([FromQuery] Guid salonId, ISender sender) =>
        {
            var result = await sender.Send(new GetEmployeesQuery(salonId));
            return result.ToHttpResult();
        })
        .WithName("GetEmployees");

        group.MapPost("/", async (CreateEmployeeRequest request, ISender sender) =>
        {
            var result = await sender.Send(new CreateEmployeeCommand(
                request.SalonId,
                request.FirstName,
                request.LastName,
                request.Phone,
                request.Specialty,
                request.EmployeeType,
                request.CreateDefaultSchedule,
                request.SendInviteEmail,
                request.InviteEmail));
            return result.Status == Ardalis.Result.ResultStatus.Ok
                ? Results.Created($"/api/employees/{result.Value.Id}", result.Value)
                : result.ToHttpResult();
        })
        .WithName("CreateEmployee");

        group.MapPatch("/{id:guid}", async (Guid id, UpdateEmployeeRequest request, ISender sender) =>
        {
            var result = await sender.Send(new UpdateEmployeeCommand(
                id,
                request.FirstName,
                request.LastName,
                request.Phone,
                request.Specialty,
                request.EmployeeType,
                request.CommissionPercentage,
                request.UseSalonAdvancePaymentPolicy,
                request.RequiresAdvancePayment,
                request.AdvancePaymentAmount));

            return result.ToHttpResult();
        })
        .WithName("UpdateEmployee");

        group.MapPost("/{id:guid}/status", async (Guid id, SetEmployeeStatusRequest request, ISender sender) =>
        {
            var result = await sender.Send(new SetEmployeeStatusCommand(id, request.IsActive));
            return result.ToHttpResult();
        })
        .WithName("SetEmployeeStatus");

        group.MapPut("/{id:guid}/schedule", async (Guid id, UpdateEmployeeScheduleRequest request, ISender sender) =>
        {
            var result = await sender.Send(new UpdateEmployeeScheduleCommand(
                id,
                request.Schedule.Select(item => new EmployeeScheduleInput(
                    item.Day,
                    item.StartsAt,
                    item.EndsAt,
                    item.IsOff)).ToList()));

            return result.ToHttpResult();
        })
        .WithName("UpdateEmployeeSchedule");

        group.MapGet("/{id:guid}/holidays", async (Guid id, ISender sender) =>
        {
            var result = await sender.Send(new GetEmployeeHolidaysQuery(id));
            return result.ToHttpResult();
        })
        .WithName("GetEmployeeHolidays");

        group.MapPost("/{id:guid}/holidays", async (Guid id, AddHolidayRequest request, ISender sender) =>
        {
            if (!DateOnly.TryParse(request.Date, out var date))
                return Results.BadRequest(new { error = "Invalid date format. Use yyyy-MM-dd." });

            var result = await sender.Send(new AddEmployeeHolidayCommand(id, date, request.Note));
            return result.Status == Ardalis.Result.ResultStatus.Ok
                ? Results.Created($"/api/employees/{id}/holidays/{result.Value.Id}", result.Value)
                : result.ToHttpResult();
        })
        .WithName("AddEmployeeHoliday");

        group.MapDelete("/{id:guid}/holidays/{hid:guid}", async (Guid id, Guid hid, ISender sender) =>
        {
            var result = await sender.Send(new RemoveEmployeeHolidayCommand(id, hid));
            return result.ToHttpResult();
        })
        .WithName("RemoveEmployeeHoliday");

        group.MapGet("/{id:guid}/promotions", async (Guid id, ISender sender, CancellationToken ct) =>
        {
            var result = await sender.Send(new GetEmployeePromotionsQuery(id), ct);
            return result.ToHttpResult();
        })
        .WithName("GetEmployeePromotions");

        group.MapPost("/{id:guid}/promotions", async (
            Guid id,
            CreateEmployeePromotionRequest request,
            ISender sender,
            CancellationToken ct) =>
        {
            var startsAtUtc = NormalizeToUtc(request.StartsAt);
            var endsAtUtc = NormalizeToUtc(request.EndsAt);

            var result = await sender.Send(new CreateEmployeePromotionCommand(
                id,
                request.ServiceId,
                request.Title,
                request.DiscountPercent,
                startsAtUtc,
                endsAtUtc), ct);

            return result.Status == Ardalis.Result.ResultStatus.Ok
                ? Results.Created($"/api/employees/{id}/promotions/{result.Value.Id}", result.Value)
                : result.ToHttpResult();
        })
        .WithName("CreateEmployeePromotion");

        group.MapPatch("/{id:guid}/promotions/{promotionId:guid}", async (
            Guid id,
            Guid promotionId,
            UpdateEmployeePromotionRequest request,
            ISender sender,
            CancellationToken ct) =>
        {
            var startsAtUtc = NormalizeToUtc(request.StartsAt);
            var endsAtUtc = NormalizeToUtc(request.EndsAt);

            var result = await sender.Send(new UpdateEmployeePromotionCommand(
                id, promotionId,
                request.Title, request.DiscountPercent,
                startsAtUtc, endsAtUtc, request.IsActive), ct);

            return result.ToHttpResult();
        })
        .WithName("UpdateEmployeePromotion");

        group.MapDelete("/{id:guid}/promotions/{promotionId:guid}", async (
            Guid id, Guid promotionId, ISender sender, CancellationToken ct) =>
        {
            var result = await sender.Send(new DeleteEmployeePromotionCommand(id, promotionId), ct);
            return result.Status == Ardalis.Result.ResultStatus.Ok
                ? Results.NoContent()
                : result.ToHttpResult();
        })
        .WithName("DeleteEmployeePromotion");

        return app;
    }

    public sealed record AddHolidayRequest(string Date, string? Note);
    public sealed record CreateEmployeeRequest(
        Guid SalonId,
        string FirstName,
        string LastName,
        string? Phone,
        string? Specialty,
        string EmployeeType,
        bool CreateDefaultSchedule,
        bool SendInviteEmail,
        string? InviteEmail);
    public sealed record UpdateEmployeeRequest(
        string FirstName,
        string LastName,
        string? Phone,
        string? Specialty = null,
        string? EmployeeType = null,
        decimal? CommissionPercentage = null,
        bool? UseSalonAdvancePaymentPolicy = null,
        bool? RequiresAdvancePayment = null,
        decimal? AdvancePaymentAmount = null);
    public sealed record SetEmployeeStatusRequest(bool IsActive);
    public sealed record UpdateEmployeeScheduleRequest(IList<EmployeeScheduleItemRequest> Schedule);
    public sealed record EmployeeScheduleItemRequest(string Day, string StartsAt, string EndsAt, bool IsOff);
    public sealed record CreateEmployeePromotionRequest(Guid ServiceId, string Title, decimal DiscountPercent, DateTime StartsAt, DateTime EndsAt);
    public sealed record UpdateEmployeePromotionRequest(string Title, decimal DiscountPercent, DateTime StartsAt, DateTime EndsAt, bool IsActive);

    private static DateTime NormalizeToUtc(DateTime value) => value.Kind switch
    {
        DateTimeKind.Utc => value,
        DateTimeKind.Local => value.ToUniversalTime(),
        _ => DateTime.SpecifyKind(value, DateTimeKind.Utc)
    };
}
