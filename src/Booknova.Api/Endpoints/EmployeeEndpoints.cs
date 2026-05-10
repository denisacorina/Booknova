using Booknova.Application.Employees.Commands.CreateEmployee;
using Booknova.Application.Employees.Commands.SetEmployeeStatus;
using Booknova.Application.Employees.Commands.UpdateEmployee;
using Booknova.Application.Employees.Commands.UpdateEmployeeSchedule;
using Booknova.Application.Employees.Queries.GetEmployees;
using MediatR;
using Microsoft.AspNetCore.Mvc;

namespace Booknova.Api.Endpoints;

public static class EmployeeEndpoints
{
    public static WebApplication MapEmployeeEndpoints(this WebApplication app)
    {
        var group = app.MapGroup("/api/employees")
            .WithTags("Employees")
            .RequireAuthorization();

        group.MapGet("/", async ([FromQuery] Guid salonId, ISender sender) =>
        {
            var result = await sender.Send(new GetEmployeesQuery(salonId));
            return result.ToHttpResult();
        })
        .WithName("GetEmployees");

        group.MapPost("/", async (CreateEmployeeCommand command, ISender sender) =>
        {
            var result = await sender.Send(command);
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

        return app;
    }

    public sealed record UpdateEmployeeRequest(
        string FirstName,
        string LastName,
        string? Phone,
        string? Specialty = null,
        decimal? CommissionPercentage = null,
        bool? UseSalonAdvancePaymentPolicy = null,
        bool? RequiresAdvancePayment = null,
        decimal? AdvancePaymentAmount = null);
    public sealed record SetEmployeeStatusRequest(bool IsActive);
    public sealed record UpdateEmployeeScheduleRequest(IList<EmployeeScheduleItemRequest> Schedule);
    public sealed record EmployeeScheduleItemRequest(string Day, string StartsAt, string EndsAt, bool IsOff);
}
