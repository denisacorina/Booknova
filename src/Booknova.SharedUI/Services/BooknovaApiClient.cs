using System.Net.Http.Json;
using System.Net.Http.Headers;
using Microsoft.AspNetCore.Components;

namespace Booknova.SharedUI.Services;

// Typed HTTP client for calling the Booknova REST API from Blazor pages.
// Registered by AddSharedUIServices() and injected directly into pages/components.
public class BooknovaApiClient(HttpClient http, NavigationManager nav, IAuthStateService authState)
{
    public string GetExternalLoginUrl(string provider, string returnUrl = "/external-login")
    {
        var absoluteReturnUrl = Uri.TryCreate(returnUrl, UriKind.Absolute, out var absolute)
            ? absolute.ToString()
            : new Uri(http.BaseAddress!, returnUrl.TrimStart('/')).ToString();

        return new Uri(http.BaseAddress!,
            $"/api/auth/external/{Uri.EscapeDataString(provider)}?returnUrl={Uri.EscapeDataString(absoluteReturnUrl)}")
            .ToString();
    }

    // ── Auth ─────────────────────────────────────────────────────────────────

    public async Task<TokenResponse?> LoginAsync(string email, string password, CancellationToken ct = default) =>
        await PostAsync<LoginRequest, TokenResponse>("/api/auth/login",
            new LoginRequest(email, password), ct);

    public async Task<TokenResponse?> RegisterAsync(
        string firstName, string lastName, string email, string password, CancellationToken ct = default) =>
        await PostAsync<RegisterRequest, TokenResponse>("/api/auth/register",
            new RegisterRequest(firstName, lastName, email, password), ct);

    // ── Bookings ─────────────────────────────────────────────────────────────

    public async Task<IList<BookingDto>?> GetBookingsAsync(
        Guid salonId, DateOnly date, CancellationToken ct = default) =>
        await GetAsync<IList<BookingDto>>(
            $"/api/bookings?salonId={salonId}&date={date:yyyy-MM-dd}", ct);

    public async Task<IList<TimeSlotDto>?> GetAvailableSlotsAsync(
        Guid employeeId, Guid serviceId, DateOnly date, CancellationToken ct = default) =>
        await GetAvailableSlotsAsync(employeeId, [serviceId], date, ct);

    public async Task<IList<TimeSlotDto>?> GetAvailableSlotsAsync(
        Guid employeeId, IList<Guid> serviceIds, DateOnly date, CancellationToken ct = default)
    {
        var serviceQuery = string.Join("&", serviceIds.Select(id => $"serviceIds={id}"));
        return await GetAsync<IList<TimeSlotDto>>(
            $"/api/bookings/available-slots?employeeId={employeeId}&date={date:yyyy-MM-dd}&{serviceQuery}", ct);
    }

    public async Task<CreatedBookingResponse?> CreateBookingAsync(
        CreateBookingRequest request, CancellationToken ct = default) =>
        await PostAsync<CreateBookingRequest, CreatedBookingResponse>("/api/bookings", request, ct);

    public async Task<bool> CancelBookingAsync(Guid bookingId, string reason, CancellationToken ct = default) =>
        await DeleteAsync($"/api/bookings/{bookingId}?reason={Uri.EscapeDataString(reason)}", ct);

    public async Task<bool> UpdateBookingStatusAsync(Guid bookingId, string status, CancellationToken ct = default) =>
        await PostNoContentAsync($"/api/bookings/{bookingId}/status", new UpdateBookingStatusRequest(status), ct);

    public async Task<bool> RescheduleBookingAsync(
        Guid bookingId,
        RescheduleBookingRequest request,
        CancellationToken ct = default) =>
        await PatchNoContentAsync($"/api/bookings/{bookingId}/reschedule", request, ct);

    // ── Salons ────────────────────────────────────────────────────────────────

    public async Task<IList<SalonDto>?> GetSalonsAsync(CancellationToken ct = default) =>
        await GetAsync<IList<SalonDto>>("/api/salons", ct);

    public async Task<SalonProfileDto?> GetSalonProfileAsync(Guid salonId, CancellationToken ct = default) =>
        await GetAsync<SalonProfileDto>($"/api/salons/{salonId}", ct);

    public async Task<SalonProfileDto?> UpdateSalonAsync(
        Guid salonId, UpdateSalonRequest request, CancellationToken ct = default) =>
        await PatchAsync<UpdateSalonRequest, SalonProfileDto>($"/api/salons/{salonId}", request, ct);

    // ── Employees ─────────────────────────────────────────────────────────────

    public async Task<IList<EmployeeDto>?> GetEmployeesAsync(Guid salonId, CancellationToken ct = default) =>
        await GetAsync<IList<EmployeeDto>>($"/api/employees?salonId={salonId}", ct);

    public async Task<EmployeeDto?> CreateEmployeeAsync(
        CreateEmployeeRequest request, CancellationToken ct = default) =>
        await PostAsync<CreateEmployeeRequest, EmployeeDto>("/api/employees", request, ct);

    public async Task<EmployeeDto?> UpdateEmployeeAsync(
        Guid employeeId, UpdateEmployeeRequest request, CancellationToken ct = default) =>
        await PatchAsync<UpdateEmployeeRequest, EmployeeDto>($"/api/employees/{employeeId}", request, ct);

    public async Task<bool> SetEmployeeStatusAsync(Guid employeeId, bool isActive, CancellationToken ct = default) =>
        await PostNoContentAsync($"/api/employees/{employeeId}/status", new SetStatusRequest(isActive), ct);

    public async Task<EmployeeDto?> UpdateEmployeeScheduleAsync(
        Guid employeeId, UpdateEmployeeScheduleRequest request, CancellationToken ct = default) =>
        await PutAsync<UpdateEmployeeScheduleRequest, EmployeeDto>($"/api/employees/{employeeId}/schedule", request, ct);

    // ── Services ──────────────────────────────────────────────────────────────

    public async Task<IList<ServiceDto>?> GetServicesAsync(Guid salonId, CancellationToken ct = default) =>
        await GetAsync<IList<ServiceDto>>($"/api/services?salonId={salonId}", ct);

    public async Task<ServiceDto?> CreateServiceAsync(
        CreateServiceRequest request, CancellationToken ct = default) =>
        await PostAsync<CreateServiceRequest, ServiceDto>("/api/services", request, ct);

    public async Task<ServiceDto?> UpdateServiceAsync(
        Guid serviceId, UpdateServiceRequest request, CancellationToken ct = default) =>
        await PatchAsync<UpdateServiceRequest, ServiceDto>($"/api/services/{serviceId}", request, ct);

    public async Task<bool> SetServiceStatusAsync(Guid serviceId, bool isActive, CancellationToken ct = default) =>
        await PostNoContentAsync($"/api/services/{serviceId}/status", new SetStatusRequest(isActive), ct);

    // ── Reports ──────────────────────────────────────────────────────────────

    public async Task<ReportSummaryDto?> GetReportSummaryAsync(
        Guid salonId, DateOnly from, DateOnly to, CancellationToken ct = default) =>
        await GetAsync<ReportSummaryDto>(
            $"/api/reports/summary?salonId={salonId}&from={from:yyyy-MM-dd}&to={to:yyyy-MM-dd}", ct);

    // ── Clients ───────────────────────────────────────────────────────────────

    public async Task<IList<ClientListDto>?> GetClientsAsync(CancellationToken ct = default) =>
        await GetAsync<IList<ClientListDto>>("/api/clients", ct);

    public async Task<IList<ClientDto>?> SearchClientsAsync(string query, CancellationToken ct = default) =>
        await GetAsync<IList<ClientDto>>($"/api/clients/search?q={Uri.EscapeDataString(query)}", ct);

    public async Task<ClientDto?> CreateClientAsync(
        CreateClientRequest request, CancellationToken ct = default) =>
        await PostAsync<CreateClientRequest, ClientDto>("/api/clients", request, ct);

    public async Task<IList<ClientBookingDto>?> GetClientBookingsAsync(Guid clientId, CancellationToken ct = default) =>
        await GetAsync<IList<ClientBookingDto>>($"/api/clients/{clientId}/bookings", ct);

    public async Task<ClientListDto?> UpdateClientAsync(
        Guid clientId, UpdateClientRequest request, CancellationToken ct = default) =>
        await PatchAsync<UpdateClientRequest, ClientListDto>($"/api/clients/{clientId}", request, ct);

    public async Task<bool> UpdateProfileAsync(string firstName, string lastName, CancellationToken ct = default)
    {
        try
        {
            await AddAuthHeadersAsync();
            var response = await http.PatchAsJsonAsync("/api/auth/me",
                new UpdateProfileRequest(firstName, lastName), ct);
            if (response.StatusCode == System.Net.HttpStatusCode.Unauthorized)
            {
                nav.NavigateTo("/login", forceLoad: true, replace: true);
                return false;
            }
            return response.IsSuccessStatusCode;
        }
        catch { return false; }
    }

    // ── Helpers ───────────────────────────────────────────────────────────────

    private async Task<TResponse?> GetAsync<TResponse>(string url, CancellationToken ct)
    {
        try
        {
            await AddAuthHeadersAsync();
            var response = await http.GetAsync(url, ct);
            if (response.StatusCode == System.Net.HttpStatusCode.Unauthorized)
            {
                NavigateToLogin();
                return default;
            }

            return response.IsSuccessStatusCode
                ? await response.Content.ReadFromJsonAsync<TResponse>(ct)
                : default;
        }
        catch { return default; }
    }

    private async Task<TResponse?> PostAsync<TRequest, TResponse>(string url, TRequest body, CancellationToken ct)
    {
        try
        {
            await AddAuthHeadersAsync();
            var response = await http.PostAsJsonAsync(url, body, ct);
            if (response.StatusCode == System.Net.HttpStatusCode.Unauthorized)
            {
                NavigateToLogin();
                return default;
            }

            return response.IsSuccessStatusCode
                ? await response.Content.ReadFromJsonAsync<TResponse>(ct)
                : default;
        }
        catch { return default; }
    }

    private async Task<TResponse?> PatchAsync<TRequest, TResponse>(string url, TRequest body, CancellationToken ct)
    {
        try
        {
            await AddAuthHeadersAsync();
            var response = await http.PatchAsJsonAsync(url, body, ct);
            if (response.StatusCode == System.Net.HttpStatusCode.Unauthorized)
            {
                NavigateToLogin();
                return default;
            }

            return response.IsSuccessStatusCode
                ? await response.Content.ReadFromJsonAsync<TResponse>(ct)
                : default;
        }
        catch { return default; }
    }

    private async Task<TResponse?> PutAsync<TRequest, TResponse>(string url, TRequest body, CancellationToken ct)
    {
        try
        {
            await AddAuthHeadersAsync();
            var response = await http.PutAsJsonAsync(url, body, ct);
            if (response.StatusCode == System.Net.HttpStatusCode.Unauthorized)
            {
                NavigateToLogin();
                return default;
            }

            return response.IsSuccessStatusCode
                ? await response.Content.ReadFromJsonAsync<TResponse>(ct)
                : default;
        }
        catch { return default; }
    }

    private async Task<bool> PostNoContentAsync<TRequest>(string url, TRequest body, CancellationToken ct)
    {
        try
        {
            await AddAuthHeadersAsync();
            var response = await http.PostAsJsonAsync(url, body, ct);
            if (response.StatusCode == System.Net.HttpStatusCode.Unauthorized)
            {
                NavigateToLogin();
                return false;
            }

            return response.IsSuccessStatusCode;
        }
        catch { return false; }
    }

    private async Task<bool> PatchNoContentAsync<TRequest>(string url, TRequest body, CancellationToken ct)
    {
        try
        {
            await AddAuthHeadersAsync();
            var response = await http.PatchAsJsonAsync(url, body, ct);
            if (response.StatusCode == System.Net.HttpStatusCode.Unauthorized)
            {
                NavigateToLogin();
                return false;
            }

            return response.IsSuccessStatusCode;
        }
        catch { return false; }
    }

    private async Task<bool> DeleteAsync(string url, CancellationToken ct)
    {
        try
        {
            await AddAuthHeadersAsync();
            var response = await http.DeleteAsync(url, ct);
            if (response.StatusCode == System.Net.HttpStatusCode.Unauthorized)
            {
                NavigateToLogin();
                return false;
            }

            return response.IsSuccessStatusCode;
        }
        catch { return false; }
    }

    // ── Request/response DTOs ─────────────────────────────────────────────────

    private async Task AddAuthHeadersAsync()
    {
        if (string.IsNullOrWhiteSpace(authState.AccessToken))
            await authState.InitializeAsync();

        if (authState.IsAuthenticated
            && authState.ExpiresAt.HasValue
            && authState.ExpiresAt.Value <= DateTime.UtcNow.AddMinutes(2)
            && !string.IsNullOrWhiteSpace(authState.RefreshToken))
        {
            await authState.RefreshAsync();
        }

        http.DefaultRequestHeaders.Authorization = string.IsNullOrWhiteSpace(authState.AccessToken)
            ? null
            : new AuthenticationHeaderValue("Bearer", authState.AccessToken);

        http.DefaultRequestHeaders.Remove("X-Tenant-Id");
        if (authState.TenantId.HasValue)
            http.DefaultRequestHeaders.TryAddWithoutValidation("X-Tenant-Id", authState.TenantId.Value.ToString());
    }

    private void NavigateToLogin()
    {
        var path = new Uri(nav.Uri).AbsolutePath;
        var loginPath = path.StartsWith("/client-portal", StringComparison.OrdinalIgnoreCase)
            ? "/client-portal/login"
            : "/login";

        nav.NavigateTo(loginPath, forceLoad: true, replace: true);
    }

    public record LoginRequest(string Email, string Password);
    public record RegisterRequest(string FirstName, string LastName, string Email, string Password);
    public record TokenResponse(string AccessToken, string RefreshToken, DateTime ExpiresAt,
                                 Guid UserId, Guid TenantId, string Email, string FullName, IList<string> Roles);

    public record BookingDto(Guid Id, Guid SalonId, Guid EmployeeId, IList<Guid> ServiceIds,
                              string ClientName, string ServiceName, string EmployeeName,
                              DateTime StartsAt, DateTime EndsAt, string Status, decimal TotalAmount,
                              bool AdvancePaymentRequired = false, decimal AdvancePaymentAmount = 0);
    public record UpdateBookingStatusRequest(string Status);
    public record RescheduleBookingRequest(Guid EmployeeId, DateTime StartsAt, DateTime EndsAt);

    public record TimeSlotDto(DateTime Start, DateTime End);

    public record CreateBookingRequest(Guid SalonId, Guid LocationId, Guid ClientId,
                                        Guid EmployeeId, Guid? ServiceId, IList<Guid>? ServiceIds, DateTime StartsAt,
                                        string? Notes);

    public record CreatedBookingResponse(Guid Id);

    public record SalonDto(Guid Id, string Name, Guid? MainLocationId);
    public record SalonProfileDto(Guid Id, string Name, string? Description, string? Website,
                                   string? ContactEmail, string? Phone, bool IsActive,
                                   bool RequiresAdvancePayment = false, decimal AdvancePaymentAmount = 0);
    public record UpdateSalonRequest(string Name, string? Description, string? Website,
                                      string? ContactEmail, string? Phone,
                                      bool RequiresAdvancePayment = false, decimal AdvancePaymentAmount = 0);
    public record EmployeeDto(Guid Id, string FullName, string Role, string? Phone, bool IsActive,
                              IList<EmployeeScheduleDto>? Schedule = null,
                              string? Specialty = null, decimal CommissionPercentage = 0,
                              bool UsesSalonAdvancePaymentPolicy = true,
                              bool RequiresAdvancePayment = false,
                              decimal AdvancePaymentAmount = 0);
    public record EmployeeScheduleDto(string Day, string StartsAt, string EndsAt);
    public record CreateEmployeeRequest(Guid SalonId, string FirstName, string LastName, string? Phone, string Specialty);
    public record UpdateEmployeeRequest(
        string FirstName,
        string LastName,
        string? Phone,
        string? Specialty = null,
        decimal? CommissionPercentage = null,
        bool? UseSalonAdvancePaymentPolicy = null,
        bool? RequiresAdvancePayment = null,
        decimal? AdvancePaymentAmount = null);
    public record UpdateEmployeeScheduleRequest(IList<EmployeeScheduleItemRequest> Schedule);
    public record EmployeeScheduleItemRequest(string Day, string StartsAt, string EndsAt, bool IsOff);
    public record ServiceDto(Guid Id, string Name, string Category, int DurationMinutes, decimal Price, bool IsActive);
    public record CreateServiceRequest(Guid SalonId, string Name, string Category, int DurationMinutes,
                                       decimal Price, string? Description, int BufferMinutes);
    public record UpdateServiceRequest(string Name, string Category, int DurationMinutes,
                                       decimal Price, string? Description, int BufferMinutes);
    public record SetStatusRequest(bool IsActive);
    public record CreateClientRequest(string FirstName, string LastName, string? Email, string? Phone);
    public record ClientDto(Guid Id, string FullName, string? Email, string? Phone);
    public record ClientListDto(Guid Id, string FullName, string? Email, string? Phone,
                                string VipLevel, int NoShowCount, bool IsBlacklisted);
    public record ClientBookingDto(Guid Id, string ServiceName, string EmployeeName,
                                   DateTime StartsAt, DateTime EndsAt, string Status, decimal TotalAmount,
                                   bool AdvancePaymentRequired = false, decimal AdvancePaymentAmount = 0);

    public record ReportSummaryDto(
        decimal TotalRevenue, int TotalBookings,
        int CompletedCount, int CancelledCount, int NoShowCount, int PendingCount, int ConfirmedCount,
        decimal PreviousPeriodRevenue, decimal? GrowthPercent,
        IList<DailyRevenueDto> DailyRevenue,
        IList<TopServiceDto> TopServices);
    public record DailyRevenueDto(DateOnly Date, decimal Revenue, int BookingCount);
    public record TopServiceDto(string ServiceName, int Count, decimal Revenue);
    public record UpdateClientRequest(string? VipLevel, bool? Blacklist, string? BlacklistReason);
    public record UpdateProfileRequest(string FirstName, string LastName);

    // ── Client portal ─────────────────────────────────────────────────────────

    public async Task<IList<MyBookingDto>?> GetMyBookingsAsync(CancellationToken ct = default) =>
        await GetAsync<IList<MyBookingDto>>("api/client/my-bookings", ct);

    public async Task<ClientProfileDto?> GetClientProfileAsync(CancellationToken ct = default) =>
        await GetAsync<ClientProfileDto>("api/client/profile", ct);

    public record MyBookingDto(Guid Id, string ServiceName, string EmployeeName, string SalonName,
        DateTime StartsAt, DateTime EndsAt, string Status, decimal TotalAmount,
        bool AdvancePaymentRequired = false, decimal AdvancePaymentAmount = 0);

    public record ClientProfileDto(string? Email, Guid? UserId, Guid? ClientId);
}
