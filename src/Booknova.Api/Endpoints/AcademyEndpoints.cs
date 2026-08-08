using Booknova.Application.Common.Interfaces;
using Booknova.Domain.Academy;
using Booknova.Domain.Tenants.Enums;
using Booknova.Infrastructure.Persistence;
using Microsoft.EntityFrameworkCore;

namespace Booknova.Api.Endpoints;

public static class AcademyEndpoints
{
    public static WebApplication MapAcademyEndpoints(this WebApplication app)
    {
        var group = app.MapGroup("/api/academy").WithTags("Academy").RequireAuthorization();

        group.MapGet("/courses", async (ICurrentTenantService tenant, AppDbContext db, Guid? salonId, bool includeInactive, CancellationToken ct) =>
        {
            var tid = tenant.GetTenantIdOrThrow();
            if (!await IsAcademyEnabledAsync(db, tid, ct))
                return Results.Forbid();

            var query = db.Courses.AsNoTracking().Where(x => x.TenantId == tid);
            if (salonId.HasValue) query = query.Where(x => x.SalonId == salonId.Value);
            if (!includeInactive) query = query.Where(x => x.IsActive);

            var items = await query
                .OrderBy(x => x.StartAtUtc)
                .Select(x => new CourseListItemDto(
                    x.Id, x.SalonId, x.Title, x.TrainerName, x.StartAtUtc, x.EndAtUtc, x.Capacity, x.Price,
                    x.DepositAmount, x.EnrollmentMode.ToString(), x.Visibility.ToString(), x.IsActive))
                .ToListAsync(ct);
            return Results.Ok(items);
        });

        group.MapPost("/courses", async (CreateCourseRequest request, ICurrentTenantService tenant, AppDbContext db, CancellationToken ct) =>
        {
            var tid = tenant.GetTenantIdOrThrow();
            if (!await IsAcademyEnabledAsync(db, tid, ct))
                return Results.Forbid();

            if (request.EndAtUtc <= request.StartAtUtc)
                return Results.BadRequest("End date must be after start date.");

            var course = new Course(
                tid,
                request.SalonId,
                request.Title,
                request.Description,
                request.TrainerName,
                request.Location,
                request.DeliveryMode,
                request.StartAtUtc,
                request.EndAtUtc,
                request.Capacity,
                request.Price,
                request.DepositAmount,
                request.Curriculum,
                request.RequiredDocumentsCsv,
                request.EnrollmentMode,
                request.Visibility,
                request.CancellationPolicy,
                request.CertificateEnabled);

            db.Courses.Add(course);
            await db.SaveChangesAsync(ct);
            return Results.Created($"/api/academy/courses/{course.Id}", new { course.Id });
        });

        group.MapPut("/courses/{id:guid}", async (Guid id, UpdateCourseRequest request, ICurrentTenantService tenant, AppDbContext db, CancellationToken ct) =>
        {
            var tid = tenant.GetTenantIdOrThrow();
            if (!await IsAcademyEnabledAsync(db, tid, ct))
                return Results.Forbid();

            var course = await db.Courses.FirstOrDefaultAsync(x => x.Id == id && x.TenantId == tid, ct);
            if (course is null) return Results.NotFound();

            course.Update(
                request.Title,
                request.Description,
                request.TrainerName,
                request.Location,
                request.DeliveryMode,
                request.StartAtUtc,
                request.EndAtUtc,
                request.Capacity,
                request.Price,
                request.DepositAmount,
                request.Curriculum,
                request.RequiredDocumentsCsv,
                request.EnrollmentMode,
                request.Visibility,
                request.CancellationPolicy,
                request.CertificateEnabled,
                request.IsActive);

            await db.SaveChangesAsync(ct);
            return Results.Ok(new { course.Id });
        });

        group.MapPost("/courses/{courseId:guid}/enrollments/direct", async (Guid courseId, DirectEnrollmentRequest request, ICurrentTenantService tenant, AppDbContext db, CancellationToken ct) =>
        {
            var tid = tenant.GetTenantIdOrThrow();
            if (!await IsAcademyEnabledAsync(db, tid, ct))
                return Results.Forbid();

            var course = await db.Courses.FirstOrDefaultAsync(x => x.Id == courseId && x.TenantId == tid && x.IsActive, ct);
            if (course is null) return Results.NotFound("Course not found.");
            if (course.EnrollmentMode != CourseEnrollmentMode.DirectBooking)
                return Results.BadRequest("Course is not in direct booking mode.");

            var activeSeats = await db.CourseEnrollments.CountAsync(x =>
                x.CourseId == courseId &&
                x.TenantId == tid &&
                (x.Status == CourseApplicationStatus.Confirmed ||
                 x.Status == CourseApplicationStatus.DepositPending ||
                 x.Status == CourseApplicationStatus.Approved), ct);
            if (activeSeats >= course.Capacity) return Results.Conflict("Course is full.");

            var existing = await db.CourseEnrollments.FirstOrDefaultAsync(x => x.CourseId == courseId && x.ClientId == request.ClientId, ct);
            if (existing is not null) return Results.Conflict("Student already has an enrollment/application for this course.");

            var due = request.PayFullAmount ? course.Price : Math.Max(course.DepositAmount, 0);
            var enrollment = new CourseEnrollment(
                tid, courseId, request.ClientId, request.FirstName, request.LastName, request.Email, request.Phone, course.Price);
            enrollment.Submit();
            enrollment.RegisterPayment(due, request.PaymentMethod, request.PaymentReference);

            db.CourseEnrollments.Add(enrollment);
            await db.SaveChangesAsync(ct);
            return Results.Created($"/api/academy/enrollments/{enrollment.Id}", new { enrollment.Id, enrollment.Status });
        });

        group.MapPost("/courses/{courseId:guid}/applications", async (Guid courseId, CreateApplicationRequest request, ICurrentTenantService tenant, AppDbContext db, CancellationToken ct) =>
        {
            var tid = tenant.GetTenantIdOrThrow();
            if (!await IsAcademyEnabledAsync(db, tid, ct))
                return Results.Forbid();

            var course = await db.Courses.FirstOrDefaultAsync(x => x.Id == courseId && x.TenantId == tid && x.IsActive, ct);
            if (course is null) return Results.NotFound("Course not found.");
            if (course.EnrollmentMode != CourseEnrollmentMode.ApplicationRequired)
                return Results.BadRequest("Course does not require an application.");

            var existing = await db.CourseEnrollments.FirstOrDefaultAsync(x => x.CourseId == courseId && x.ClientId == request.ClientId, ct);
            if (existing is not null) return Results.Conflict("Application already exists for this student and course.");

            var enrollment = new CourseEnrollment(
                tid, courseId, request.ClientId, request.FirstName, request.LastName, request.Email, request.Phone, course.Price);
            enrollment.Submit();
            enrollment.MarkUnderReview();
            db.CourseEnrollments.Add(enrollment);
            await db.SaveChangesAsync(ct);

            if (request.Documents is not null)
            {
                foreach (var doc in request.Documents.Where(d => !string.IsNullOrWhiteSpace(d.FileName)))
                {
                    if (doc.FileSizeBytes <= 0 || doc.FileSizeBytes > 20 * 1024 * 1024)
                        return Results.BadRequest("Invalid document size. Max is 20MB.");
                    var entity = new CourseEnrollmentDocument(
                        tid,
                        enrollment.Id,
                        doc.DocumentType,
                        doc.FileName,
                        doc.StoragePath,
                        doc.MimeType,
                        doc.FileSizeBytes);
                    db.CourseEnrollmentDocuments.Add(entity);
                }
                await db.SaveChangesAsync(ct);
            }

            return Results.Created($"/api/academy/enrollments/{enrollment.Id}", new { enrollment.Id, enrollment.Status });
        });

        group.MapPost("/enrollments/{id:guid}/review", async (Guid id, ReviewApplicationRequest request, ICurrentTenantService tenant, AppDbContext db, CancellationToken ct) =>
        {
            var tid = tenant.GetTenantIdOrThrow();
            if (!await IsAcademyEnabledAsync(db, tid, ct))
                return Results.Forbid();

            var enrollment = await db.CourseEnrollments
                .Join(db.Courses, e => e.CourseId, c => c.Id, (e, c) => new { e, c })
                .Where(x => x.e.Id == id && x.e.TenantId == tid)
                .FirstOrDefaultAsync(ct);

            if (enrollment is null) return Results.NotFound();
            var activeSeats = await db.CourseEnrollments.CountAsync(x =>
                x.CourseId == enrollment.e.CourseId &&
                x.TenantId == tid &&
                (x.Status == CourseApplicationStatus.Confirmed ||
                 x.Status == CourseApplicationStatus.DepositPending ||
                 x.Status == CourseApplicationStatus.Approved), ct);

            switch (request.Decision)
            {
                case AcademyReviewDecision.MoreInfo:
                    enrollment.e.RequestMoreInfo(request.Note ?? "More information requested.");
                    break;
                case AcademyReviewDecision.Reject:
                    enrollment.e.Reject(request.Note ?? "Application rejected.");
                    break;
                case AcademyReviewDecision.Waitlist:
                    enrollment.e.MarkWaitlisted(request.Note ?? "Course is currently full.");
                    break;
                case AcademyReviewDecision.Approve:
                    if (activeSeats >= enrollment.c.Capacity)
                    {
                        enrollment.e.MarkWaitlisted("Approved, but course became full before confirmation.");
                    }
                    else
                    {
                        enrollment.e.Approve(enrollment.c.DepositAmount > 0, request.PaymentDueAtUtc);
                    }
                    break;
            }

            await db.SaveChangesAsync(ct);
            return Results.Ok(new { enrollment.e.Id, enrollment.e.Status });
        });

        group.MapPost("/enrollments/{id:guid}/payment", async (Guid id, RegisterApplicationPaymentRequest request, ICurrentTenantService tenant, AppDbContext db, CancellationToken ct) =>
        {
            var tid = tenant.GetTenantIdOrThrow();
            if (!await IsAcademyEnabledAsync(db, tid, ct))
                return Results.Forbid();

            var enrollment = await db.CourseEnrollments.FirstOrDefaultAsync(x => x.Id == id && x.TenantId == tid, ct);
            if (enrollment is null) return Results.NotFound();

            enrollment.RegisterPayment(request.Amount, request.PaymentMethod, request.PaymentReference);
            await db.SaveChangesAsync(ct);
            return Results.Ok(new { enrollment.Id, enrollment.Status, enrollment.AmountPaid, enrollment.AmountDue });
        });

        group.MapGet("/enrollments", async (ICurrentTenantService tenant, AppDbContext db, Guid? courseId, CourseApplicationStatus? status, CancellationToken ct) =>
        {
            var tid = tenant.GetTenantIdOrThrow();
            if (!await IsAcademyEnabledAsync(db, tid, ct))
                return Results.Forbid();

            var query = db.CourseEnrollments.AsNoTracking().Where(x => x.TenantId == tid);
            if (courseId.HasValue) query = query.Where(x => x.CourseId == courseId.Value);
            if (status.HasValue) query = query.Where(x => x.Status == status.Value);

            var items = await query
                .OrderByDescending(x => x.CreatedAt)
                .Select(x => new EnrollmentListItemDto(
                    x.Id, x.CourseId, x.ClientId, x.FirstName, x.LastName, x.Email, x.Status.ToString(), x.AmountDue, x.AmountPaid, x.CreatedAt))
                .ToListAsync(ct);

            return Results.Ok(items);
        });

        return app;
    }

    private static async Task<bool> IsAcademyEnabledAsync(AppDbContext db, Guid tenantId, CancellationToken ct)
    {
        var plan = await db.TenantSubscriptions
            .Where(x => x.TenantId == tenantId && x.ExpiresAt >= DateTime.UtcNow)
            .OrderByDescending(x => x.Plan)
            .Select(x => x.Plan)
            .FirstOrDefaultAsync(ct);

        return plan is SubscriptionPlan.WhiteLabel or SubscriptionPlan.Academy or SubscriptionPlan.Enterprise;
    }

    public sealed record CreateCourseRequest(
        Guid SalonId,
        string Title,
        string Description,
        string TrainerName,
        string Location,
        CourseDeliveryMode DeliveryMode,
        DateTime StartAtUtc,
        DateTime EndAtUtc,
        int Capacity,
        decimal Price,
        decimal DepositAmount,
        string Curriculum,
        string RequiredDocumentsCsv,
        CourseEnrollmentMode EnrollmentMode,
        CourseVisibility Visibility,
        string CancellationPolicy,
        bool CertificateEnabled);

    public sealed record UpdateCourseRequest(
        string Title,
        string Description,
        string TrainerName,
        string Location,
        CourseDeliveryMode DeliveryMode,
        DateTime StartAtUtc,
        DateTime EndAtUtc,
        int Capacity,
        decimal Price,
        decimal DepositAmount,
        string Curriculum,
        string RequiredDocumentsCsv,
        CourseEnrollmentMode EnrollmentMode,
        CourseVisibility Visibility,
        string CancellationPolicy,
        bool CertificateEnabled,
        bool IsActive);

    public sealed record DirectEnrollmentRequest(
        Guid ClientId,
        string FirstName,
        string LastName,
        string Email,
        string Phone,
        bool PayFullAmount,
        string PaymentMethod,
        string? PaymentReference);

    public sealed record CreateApplicationRequest(
        Guid ClientId,
        string FirstName,
        string LastName,
        string Email,
        string Phone,
        List<CreateApplicationDocumentRequest>? Documents);

    public sealed record CreateApplicationDocumentRequest(
        string DocumentType,
        string FileName,
        string StoragePath,
        string MimeType,
        long FileSizeBytes);

    public sealed record ReviewApplicationRequest(
        AcademyReviewDecision Decision,
        string? Note,
        DateTime? PaymentDueAtUtc);

    public sealed record RegisterApplicationPaymentRequest(
        decimal Amount,
        string PaymentMethod,
        string? PaymentReference);

    public sealed record CourseListItemDto(
        Guid Id,
        Guid SalonId,
        string Title,
        string TrainerName,
        DateTime StartAtUtc,
        DateTime EndAtUtc,
        int Capacity,
        decimal Price,
        decimal DepositAmount,
        string EnrollmentMode,
        string Visibility,
        bool IsActive);

    public sealed record EnrollmentListItemDto(
        Guid Id,
        Guid CourseId,
        Guid ClientId,
        string FirstName,
        string LastName,
        string Email,
        string Status,
        decimal AmountDue,
        decimal AmountPaid,
        DateTime CreatedAt);
}

public enum AcademyReviewDecision
{
    Approve = 0,
    Reject = 1,
    MoreInfo = 2,
    Waitlist = 3
}
