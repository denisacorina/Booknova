using System.Net.Http.Json;
using System.Net.Http.Headers;
using System.Text.Json;
using Microsoft.AspNetCore.Components;

namespace Booknova.SharedUI.Services;

// Typed HTTP client for calling the Booknova REST API from Blazor pages.
// Registered by AddSharedUIServices() and injected directly into pages/components.
public class BooknovaApiClient(HttpClient http, NavigationManager nav, IAuthStateService authState)
{
    public string? LastError { get; private set; }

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

    public async Task<bool> ForgotPasswordAsync(string email, CancellationToken ct = default) =>
        await PostNoContentAsync("/api/auth/forgot-password", new ForgotPasswordRequest(email), ct);

    public async Task<bool> ResetPasswordAsync(string email, string token, string newPassword, CancellationToken ct = default) =>
        await PostNoContentAsync("/api/auth/reset-password", new ResetPasswordRequest(email, token, newPassword), ct);

    // ── Bookings ─────────────────────────────────────────────────────────────

    public async Task<PagedBookingsResult?> GetBookingsAsync(
        Guid salonId, DateOnly date, int page = 1, int pageSize = 25, CancellationToken ct = default) =>
        await GetAsync<PagedBookingsResult>(
            $"/api/bookings?salonId={salonId}&date={date:yyyy-MM-dd}&page={page}&pageSize={pageSize}", ct);

    public async Task<IList<TimeSlotDto>?> GetAvailableSlotsAsync(
        Guid employeeId, Guid serviceId, DateOnly date, Guid? locationId = null, CancellationToken ct = default) =>
        await GetAvailableSlotsAsync(employeeId, [serviceId], date, locationId, ct);

    public async Task<IList<TimeSlotDto>?> GetAvailableSlotsAsync(
        Guid employeeId, IList<Guid> serviceIds, DateOnly date, Guid? locationId = null, CancellationToken ct = default)
    {
        var serviceQuery = string.Join("&", serviceIds.Select(id => $"serviceIds={id}"));
        var locationQuery = locationId.HasValue ? $"&locationId={locationId.Value}" : string.Empty;
        return await GetAsync<IList<TimeSlotDto>>(
            $"/api/bookings/available-slots?employeeId={employeeId}&date={date:yyyy-MM-dd}{locationQuery}&{serviceQuery}", ct);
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

    public async Task<bool> CompleteBookingWithNoteAsync(Guid bookingId, string? stylistNote, CancellationToken ct = default) =>
        await PostNoContentAsync($"/api/bookings/{bookingId}/complete-with-note", new CompleteBookingWithNoteRequest(stylistNote), ct);

    public async Task<bool> StartBookingAsync(Guid bookingId, CancellationToken ct = default) =>
        await PostNoContentAsync($"/api/bookings/{bookingId}/start", new { }, ct);

    public async Task<bool> MarkBookingPaidAsync(Guid bookingId, CancellationToken ct = default) =>
        await PostNoContentAsync($"/api/bookings/{bookingId}/mark-paid", new { }, ct);

    // ── Salons ────────────────────────────────────────────────────────────────

    public async Task<IList<SalonDto>?> GetSalonsAsync(CancellationToken ct = default) =>
        await GetAsync<IList<SalonDto>>("/api/salons", ct);

    public async Task<SalonProfileDto?> GetSalonProfileAsync(Guid salonId, CancellationToken ct = default) =>
        await GetAsync<SalonProfileDto>($"/api/salons/{salonId}", ct);

    public async Task<SalonProfileDto?> UpdateSalonAsync(
        Guid salonId, UpdateSalonRequest request, CancellationToken ct = default) =>
        await PatchAsync<UpdateSalonRequest, SalonProfileDto>($"/api/salons/{salonId}", request, ct);

    public async Task<IList<SalonOfferDto>?> GetSalonOffersAsync(Guid salonId, Guid? serviceId = null, CancellationToken ct = default)
    {
        var query = serviceId.HasValue ? $"?serviceId={serviceId.Value}" : string.Empty;
        return await GetAsync<IList<SalonOfferDto>>($"/api/salons/{salonId}/offers{query}", ct);
    }

    public async Task<bool> UpdateSalonLocationCoordinatesAsync(Guid salonId, Guid locationId, decimal? latitude, decimal? longitude, CancellationToken ct = default) =>
        await PatchNoContentAsync($"/api/salons/{salonId}/locations/{locationId}/coordinates", new UpdateLocationCoordinatesRequest(latitude, longitude), ct);

    public async Task<bool> SetLocationWorkingHoursAsync(Guid salonId, Guid locationId, IList<SetWorkingHoursRequest> entries, CancellationToken ct = default) =>
        await PutNoContentAsync($"/api/salons/{salonId}/locations/{locationId}/working-hours", entries, ct);

    public async Task<SalonOfferDto?> CreateSalonOfferAsync(Guid salonId, CreateOfferRequest request, CancellationToken ct = default) =>
        await PostAsync<CreateOfferRequest, SalonOfferDto>($"/api/salons/{salonId}/offers", request, ct);

    public async Task<SalonOfferDto?> UpdateSalonOfferAsync(Guid salonId, Guid offerId, decimal effectivePrice, CancellationToken ct = default) =>
        await PatchAsync<UpdateOfferRequest, SalonOfferDto>($"/api/salons/{salonId}/offers/{offerId}", new UpdateOfferRequest(effectivePrice), ct);

    public async Task<bool> DeleteSalonOfferAsync(Guid salonId, Guid offerId, CancellationToken ct = default) =>
        await DeleteAsync($"/api/salons/{salonId}/offers/{offerId}", ct);

    // ── Employees ─────────────────────────────────────────────────────────────

    public async Task<EmployeeDto?> GetCurrentEmployeeAsync(CancellationToken ct = default) =>
        await GetAsync<EmployeeDto>("/api/employees/me", ct);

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

    public async Task<IList<HolidayDto>?> GetEmployeeHolidaysAsync(Guid employeeId, CancellationToken ct = default) =>
        await GetAsync<IList<HolidayDto>>($"/api/employees/{employeeId}/holidays", ct);

    public async Task<HolidayDto?> AddEmployeeHolidayAsync(
        Guid employeeId, AddHolidayRequest request, CancellationToken ct = default) =>
        await PostAsync<AddHolidayRequest, HolidayDto>($"/api/employees/{employeeId}/holidays", request, ct);

    public async Task<bool> RemoveEmployeeHolidayAsync(Guid employeeId, Guid holidayId, CancellationToken ct = default) =>
        await DeleteAsync($"/api/employees/{employeeId}/holidays/{holidayId}", ct);

    public async Task<IList<EmployeeServicePromotionDto>?> GetEmployeePromotionsAsync(Guid employeeId, CancellationToken ct = default) =>
        await GetAsync<IList<EmployeeServicePromotionDto>>($"/api/employees/{employeeId}/promotions", ct);

    public async Task<EmployeeServicePromotionDto?> CreateEmployeePromotionAsync(Guid employeeId, CreateEmployeeServicePromotionRequest request, CancellationToken ct = default) =>
        await PostAsync<CreateEmployeeServicePromotionRequest, EmployeeServicePromotionDto>($"/api/employees/{employeeId}/promotions", request, ct);

    public async Task<EmployeeServicePromotionDto?> UpdateEmployeePromotionAsync(Guid employeeId, Guid promotionId, UpdateEmployeeServicePromotionRequest request, CancellationToken ct = default) =>
        await PatchAsync<UpdateEmployeeServicePromotionRequest, EmployeeServicePromotionDto>($"/api/employees/{employeeId}/promotions/{promotionId}", request, ct);

    public async Task<bool> DeleteEmployeePromotionAsync(Guid employeeId, Guid promotionId, CancellationToken ct = default) =>
        await DeleteAsync($"/api/employees/{employeeId}/promotions/{promotionId}", ct);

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

    // ── Blocked Slots ─────────────────────────────────────────────────────────

    public async Task<IList<BlockedSlotDto>?> GetBlockedSlotsAsync(
        Guid salonId, DateOnly date, CancellationToken ct = default) =>
        await GetAsync<IList<BlockedSlotDto>>(
            $"/api/blocked-slots?salonId={salonId}&date={date:yyyy-MM-dd}", ct);

    public async Task<BlockedSlotDto?> CreateBlockedSlotAsync(
        CreateBlockedSlotRequest request, CancellationToken ct = default) =>
        await PostAsync<CreateBlockedSlotRequest, BlockedSlotDto>("/api/blocked-slots", request, ct);

    public async Task<bool> DeleteBlockedSlotAsync(Guid id, CancellationToken ct = default) =>
        await DeleteAsync($"/api/blocked-slots/{id}", ct);

    // Marketplace
    public async Task<IList<MarketplaceDiscoveryDto>?> GetMarketplaceDiscoveryAsync(string? q, CancellationToken ct = default) =>
        await GetAsync<IList<MarketplaceDiscoveryDto>>($"/api/marketplace/discovery?q={Uri.EscapeDataString(q ?? string.Empty)}", ct);

    public async Task<IList<MarketplacePromotionDto>?> GetMarketplacePromotionsAsync(CancellationToken ct = default) =>
        await GetAsync<IList<MarketplacePromotionDto>>("/api/marketplace/promotions", ct);

    public async Task<IList<LastMinuteSlotDto>?> GetLastMinuteSlotsAsync(Guid salonId, DateTime fromUtc, DateTime toUtc, CancellationToken ct = default) =>
        await GetAsync<IList<LastMinuteSlotDto>>($"/api/marketplace/last-minute-slots?salonId={salonId}&fromUtc={Uri.EscapeDataString(fromUtc.ToString("O"))}&toUtc={Uri.EscapeDataString(toUtc.ToString("O"))}", ct);

    public async Task<IdResponse?> CreateMarketplacePromotionAsync(CreateMarketplacePromotionRequest request, CancellationToken ct = default) =>
        await PostAsync<CreateMarketplacePromotionRequest, IdResponse>("/api/marketplace/promotions", request, ct);

    // White label
    public async Task<WhiteLabelSettingsDto?> GetWhiteLabelSettingsAsync(CancellationToken ct = default) =>
        await GetAsync<WhiteLabelSettingsDto>("/api/white-label/settings", ct);

    public async Task<WhiteLabelSettingsDto?> UpdateWhiteLabelSettingsAsync(UpdateWhiteLabelSettingsRequest request, CancellationToken ct = default) =>
        await PutAsync<UpdateWhiteLabelSettingsRequest, WhiteLabelSettingsDto>("/api/white-label/settings", request, ct);
    public async Task<WhiteLabelOptionsDto?> GetWhiteLabelSettingsOptionsAsync(CancellationToken ct = default) =>
        await GetAsync<WhiteLabelOptionsDto>("/api/white-label/settings/options", ct);

    // Reviews
    public async Task<IList<ReviewDto>?> GetSalonReviewsAsync(Guid salonId, CancellationToken ct = default) =>
        await GetAsync<IList<ReviewDto>>($"/api/reviews/salon/{salonId}", ct);

    public async Task<ReviewCreateResponse?> CreateReviewAsync(CreateReviewRequest request, CancellationToken ct = default) =>
        await PostAsync<CreateReviewRequest, ReviewCreateResponse>("/api/reviews", request, ct);

    public async Task<bool> ModerateReviewAsync(Guid reviewId, bool hide, CancellationToken ct = default) =>
        await PostNoContentAsync($"/api/reviews/{reviewId}/moderate", new ModerateReviewRequest(hide), ct);

    // Advanced booking
    public async Task<GroupBookingResponse?> CreateGroupBookingAsync(CreateGroupBookingRequest request, CancellationToken ct = default) =>
        await PostAsync<CreateGroupBookingRequest, GroupBookingResponse>("/api/advanced-booking/group", request, ct);

    public async Task<IdResponse?> CreateRecurringTemplateAsync(CreateRecurringTemplateRequest request, CancellationToken ct = default) =>
        await PostAsync<CreateRecurringTemplateRequest, IdResponse>("/api/advanced-booking/recurring", request, ct);

    public async Task<IdResponse?> CreateFamilyMemberAsync(CreateFamilyMemberRequest request, CancellationToken ct = default) =>
        await PostAsync<CreateFamilyMemberRequest, IdResponse>("/api/advanced-booking/family-members", request, ct);

    public async Task<IList<FamilyMemberDto>?> GetFamilyMembersAsync(Guid clientId, CancellationToken ct = default) =>
        await GetAsync<IList<FamilyMemberDto>>($"/api/advanced-booking/family-members?clientId={clientId}", ct);

    public async Task<bool> DeleteFamilyMemberAsync(Guid familyMemberId, CancellationToken ct = default) =>
        await DeleteAsync($"/api/advanced-booking/family-members/{familyMemberId}", ct);

    public async Task<IdResponse?> CreateWaitlistEntryAsync(CreateWaitlistEntryRequest request, CancellationToken ct = default) =>
        await PostAsync<CreateWaitlistEntryRequest, IdResponse>("/api/advanced-booking/waitlist", request, ct);

    public async Task<QueueEntryCreateResponse?> CreateQueueEntryAsync(CreateQueueEntryRequest request, CancellationToken ct = default) =>
        await PostAsync<CreateQueueEntryRequest, QueueEntryCreateResponse>("/api/advanced-booking/queue", request, ct);

    public async Task<IList<RecurringTemplateDto>?> GetRecurringTemplatesAsync(Guid salonId, CancellationToken ct = default) =>
        await GetAsync<IList<RecurringTemplateDto>>($"/api/advanced-booking/recurring?salonId={salonId}", ct);

    public async Task<bool> DeleteRecurringTemplateAsync(Guid id, CancellationToken ct = default) =>
        await DeleteAsync($"/api/advanced-booking/recurring/{id}", ct);

    public async Task<IList<WaitlistEntryDto>?> GetWaitlistEntriesAsync(Guid salonId, CancellationToken ct = default) =>
        await GetAsync<IList<WaitlistEntryDto>>($"/api/advanced-booking/waitlist?salonId={salonId}", ct);

    public async Task<bool> DeleteWaitlistEntryAsync(Guid id, CancellationToken ct = default) =>
        await DeleteAsync($"/api/advanced-booking/waitlist/{id}", ct);

    public async Task<WaitlistClaimTokenDto?> CreateWaitlistClaimTokenAsync(Guid waitlistEntryId, CancellationToken ct = default) =>
        await PostAsync<object, WaitlistClaimTokenDto>($"/api/advanced-booking/waitlist/{waitlistEntryId}/claim-token", new { }, ct);

    public async Task<WaitlistClaimResultDto?> ClaimWaitlistEntryAsync(Guid waitlistEntryId, string token, CancellationToken ct = default) =>
        await PostAsync<WaitlistClaimRequest, WaitlistClaimResultDto>($"/api/advanced-booking/waitlist/{waitlistEntryId}/claim", new WaitlistClaimRequest(token), ct);

    public async Task<IList<QueueEntryDto>?> GetQueueEntriesAsync(Guid salonId, CancellationToken ct = default) =>
        await GetAsync<IList<QueueEntryDto>>($"/api/advanced-booking/queue?salonId={salonId}", ct);

    public async Task<bool> ServeQueueEntryAsync(Guid id, CancellationToken ct = default)
    {
        try
        {
            await AddAuthHeadersAsync();
            var response = await http.PostAsync($"/api/advanced-booking/queue/{id}/serve", null, ct);
            return response.IsSuccessStatusCode;
        }
        catch { return false; }
    }

    // Loyalty
    public async Task<IdResponse?> CreateLoyaltyWalletAsync(CreateLoyaltyWalletRequest request, CancellationToken ct = default) =>
        await PostAsync<CreateLoyaltyWalletRequest, IdResponse>("/api/loyalty/wallet", request, ct);

    public async Task<LoyaltyWalletDto?> AddWalletPointsAsync(Guid walletId, int points, CancellationToken ct = default) =>
        await PostAsync<AddPointsRequest, LoyaltyWalletDto>($"/api/loyalty/wallet/{walletId}/points", new AddPointsRequest(points), ct);

    public async Task<IdResponse?> CreateReferralAsync(CreateReferralRequest request, CancellationToken ct = default) =>
        await PostAsync<CreateReferralRequest, IdResponse>("/api/loyalty/referrals", request, ct);

    public async Task<IList<ReferralRecordDto>?> GetReferralsByClientAsync(Guid clientId, CancellationToken ct = default) =>
        await GetAsync<IList<ReferralRecordDto>>($"/api/loyalty/referrals/by-client/{clientId}", ct);

    public async Task<IList<RebookingCandidateDto>?> GetRebookingCandidatesAsync(int days, CancellationToken ct = default) =>
        await GetAsync<IList<RebookingCandidateDto>>($"/api/loyalty/rebooking-candidates?days={days}", ct);

    public async Task<LoyaltyWalletDto?> GetLoyaltyWalletByClientAsync(Guid clientId, CancellationToken ct = default) =>
        await GetAsync<LoyaltyWalletDto>($"/api/loyalty/wallet/by-client/{clientId}", ct);

    public async Task<LoyaltyWalletDto?> RedeemRewardAsync(Guid walletId, int cost, string rewardTitle, CancellationToken ct = default) =>
        await PostAsync<RedeemRewardRequest, LoyaltyWalletDto>($"/api/loyalty/wallet/{walletId}/redeem", new(cost, rewardTitle), ct);

    // Admin
    public async Task<AdminDashboardDto?> GetAdminDashboardAsync(CancellationToken ct = default) =>
        await GetAsync<AdminDashboardDto>("/api/admin/dashboard", ct);

    public async Task<bool> ModerateTenantAsync(Guid tenantId, ModerateTenantRequest request, CancellationToken ct = default) =>
        await PostNoContentAsync($"/api/admin/tenants/{tenantId}/moderation", request, ct);

    public async Task<CountryTaxSettingDto?> UpsertCountryTaxAsync(UpsertCountryTaxRequest request, CancellationToken ct = default) =>
        await PostAsync<UpsertCountryTaxRequest, CountryTaxSettingDto>("/api/admin/country-tax", request, ct);
    public async Task<IList<CountryTaxSettingDto>?> GetCountryTaxesAsync(CancellationToken ct = default) =>
        await GetAsync<IList<CountryTaxSettingDto>>("/api/admin/country-tax", ct);
    public async Task<IList<TenantItemDto>?> GetTenantsAsync(CancellationToken ct = default) =>
        await GetAsync<IList<TenantItemDto>>("/api/admin/tenants", ct);

    // ── Reports ──────────────────────────────────────────────────────────────

    public async Task<ReportSummaryDto?> GetReportSummaryAsync(
        Guid salonId, DateOnly from, DateOnly to, CancellationToken ct = default) =>
        await GetAsync<ReportSummaryDto>(
            $"/api/reports/summary?salonId={salonId}&from={from:yyyy-MM-dd}&to={to:yyyy-MM-dd}", ct);

    public async Task<RevenueReportDto?> GetRevenueReportAsync(
        DateOnly from, DateOnly to, CancellationToken ct = default) =>
        await GetAsync<RevenueReportDto>(
            $"/api/reports/revenue?from={from:yyyy-MM-dd}&to={to:yyyy-MM-dd}", ct);

    public async Task<ClientRetentionReportDto?> GetClientRetentionReportAsync(
        CancellationToken ct = default) =>
        await GetAsync<ClientRetentionReportDto>("/api/reports/retention", ct);

    // ── Report DTOs ───────────────────────────────────────────────────────────

    public record RevenueReportDto(
        decimal TotalRevenue,
        decimal AverageRevenuePerDay,
        int TotalBookings,
        int CompletedBookings,
        int CancelledBookings,
        int NoShowBookings,
        decimal CompletionRate,
        IReadOnlyList<RevenueReportDailyDto> DailyBreakdown,
        IReadOnlyList<RevenueReportServiceDto> TopServices,
        IReadOnlyList<RevenueReportEmployeeDto> TopEmployees);

    public record RevenueReportDailyDto(DateOnly Date, decimal Revenue, int Bookings);
    public record RevenueReportServiceDto(Guid ServiceId, string ServiceName, decimal Revenue, int Bookings);
    public record RevenueReportEmployeeDto(Guid EmployeeId, string EmployeeName, decimal Revenue, int Bookings);

    public record ClientRetentionReportDto(
        int TotalActiveClients,
        int NewClientsThisMonth,
        int ReturnedClientsThisMonth,
        int ChurnedClients,
        decimal RetentionRate,
        IReadOnlyList<ClientSegmentDto> Segments);

    public record ClientSegmentDto(string Segment, int Count);

    // ── Clients ───────────────────────────────────────────────────────────────

    public async Task<IList<ClientListDto>?> GetClientsAsync(CancellationToken ct = default) =>
        await GetAsync<IList<ClientListDto>>("/api/clients", ct);
    public async Task<IList<ClientDto>?> GetReturningClientsAsync(CancellationToken ct = default) =>
        await GetAsync<IList<ClientDto>>("/api/clients/returning", ct);

    public async Task<IList<ClientDto>?> SearchClientsAsync(string query, CancellationToken ct = default) =>
        await GetAsync<IList<ClientDto>>($"/api/clients/search?q={Uri.EscapeDataString(query)}", ct);

    public async Task<ClientDto?> CreateClientAsync(
        CreateClientRequest request, CancellationToken ct = default) =>
        await PostAsync<CreateClientRequest, ClientDto>("/api/clients", request, ct);

    public async Task<IList<ClientBookingDto>?> GetClientBookingsAsync(Guid clientId, CancellationToken ct = default) =>
        await GetAsync<IList<ClientBookingDto>>($"/api/clients/{clientId}/bookings", ct);

    public async Task<ClientDetailsDto?> GetClientDetailsAsync(Guid clientId, CancellationToken ct = default) =>
        await GetAsync<ClientDetailsDto>($"/api/clients/{clientId}", ct);

    public async Task<ClientNoteDto?> AddClientNoteAsync(
        Guid clientId, AddClientNoteRequest request, CancellationToken ct = default) =>
        await PostAsync<AddClientNoteRequest, ClientNoteDto>($"/api/clients/{clientId}/notes", request, ct);

    public async Task<ClientPreferenceDto?> SetClientPreferenceAsync(
        Guid clientId, string key, SetClientPreferenceRequest request, CancellationToken ct = default) =>
        await PutAsync<SetClientPreferenceRequest, ClientPreferenceDto>(
            $"/api/clients/{clientId}/preferences/{Uri.EscapeDataString(key)}", request, ct);

    public async Task<ClientListDto?> UpdateClientAsync(
        Guid clientId, UpdateClientRequest request, CancellationToken ct = default) =>
        await PatchAsync<UpdateClientRequest, ClientListDto>($"/api/clients/{clientId}", request, ct);

    public async Task<ClientExportDto?> ExportClientDataAsync(Guid clientId, CancellationToken ct = default) =>
        await GetAsync<ClientExportDto>($"/api/clients/{clientId}/export", ct);

    public async Task<bool> DeleteClientAccountAsync(Guid clientId, CancellationToken ct = default) =>
        await DeleteAsync($"/api/clients/{clientId}/account", ct);

    // ── Marketing Campaigns ───────────────────────────────────────────────────

    public async Task<List<CampaignDto>?> GetCampaignsAsync(CancellationToken ct = default) =>
        await GetAsync<List<CampaignDto>>("/api/campaigns", ct);

    public async Task<Guid?> CreateCampaignAsync(CreateCampaignRequest request, CancellationToken ct = default)
    {
        var result = await PostAsync<CreateCampaignRequest, IdResponse>("/api/campaigns", request, ct);
        return result?.Id;
    }

    public async Task<bool> CancelCampaignAsync(Guid id, CancellationToken ct = default) =>
        await DeleteAsync($"/api/campaigns/{id}", ct);

    // ── Audit Logs ───────────────────────────────────────────────────────────

    public async Task<List<AuditLogDto>?> GetAuditLogsAsync(int page = 1, int pageSize = 50, CancellationToken ct = default) =>
        await GetAsync<List<AuditLogDto>>($"/api/audit-logs?page={page}&pageSize={pageSize}", ct);

    // ── Subscription ─────────────────────────────────────────────────────────

    public async Task<SubscriptionDto?> GetSubscriptionAsync(CancellationToken ct = default) =>
        await GetAsync<SubscriptionDto>("/api/subscription/", ct);

    // ── Academy ───────────────────────────────────────────────────────────────

    public async Task<IList<AcademyCourseDto>?> GetAcademyCoursesAsync(Guid? salonId = null, bool includeInactive = false, CancellationToken ct = default)
    {
        var q = includeInactive ? "&includeInactive=true" : string.Empty;
        var s = salonId.HasValue ? $"?salonId={salonId.Value}" : "?";
        return await GetAsync<IList<AcademyCourseDto>>($"/api/academy/courses{s}{q}", ct);
    }

    public async Task<IdResponse?> CreateAcademyCourseAsync(CreateAcademyCourseRequest request, CancellationToken ct = default) =>
        await PostAsync<CreateAcademyCourseRequest, IdResponse>("/api/academy/courses", request, ct);

    public async Task<IdResponse?> UpdateAcademyCourseAsync(Guid id, UpdateAcademyCourseRequest request, CancellationToken ct = default) =>
        await PutAsync<UpdateAcademyCourseRequest, IdResponse>($"/api/academy/courses/{id}", request, ct);

    public async Task<IList<AcademyEnrollmentDto>?> GetAcademyEnrollmentsAsync(Guid? courseId = null, string? status = null, CancellationToken ct = default)
    {
        var q = new List<string>();
        if (courseId.HasValue) q.Add($"courseId={courseId.Value}");
        if (!string.IsNullOrEmpty(status)) q.Add($"status={status}");
        var qs = q.Count > 0 ? "?" + string.Join("&", q) : string.Empty;
        return await GetAsync<IList<AcademyEnrollmentDto>>($"/api/academy/enrollments{qs}", ct);
    }

    public async Task<AcademyEnrollmentStatusResponse?> DirectEnrollAsync(Guid courseId, AcademyDirectEnrollRequest request, CancellationToken ct = default) =>
        await PostAsync<AcademyDirectEnrollRequest, AcademyEnrollmentStatusResponse>($"/api/academy/courses/{courseId}/enrollments/direct", request, ct);

    public async Task<AcademyEnrollmentStatusResponse?> CreateAcademyApplicationAsync(Guid courseId, CreateAcademyApplicationRequest request, CancellationToken ct = default) =>
        await PostAsync<CreateAcademyApplicationRequest, AcademyEnrollmentStatusResponse>($"/api/academy/courses/{courseId}/applications", request, ct);

    public async Task<AcademyEnrollmentStatusResponse?> ReviewAcademyEnrollmentAsync(Guid enrollmentId, AcademyReviewRequest request, CancellationToken ct = default) =>
        await PostAsync<AcademyReviewRequest, AcademyEnrollmentStatusResponse>($"/api/academy/enrollments/{enrollmentId}/review", request, ct);

    public async Task<AcademyPaymentResponse?> RegisterAcademyPaymentAsync(Guid enrollmentId, AcademyRegisterPaymentRequest request, CancellationToken ct = default) =>
        await PostAsync<AcademyRegisterPaymentRequest, AcademyPaymentResponse>($"/api/academy/enrollments/{enrollmentId}/payment", request, ct);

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
            LastError = null;
            await AddAuthHeadersAsync();
            var response = await http.GetAsync(url, ct);
            if (response.StatusCode == System.Net.HttpStatusCode.Unauthorized)
            {
                NavigateToLogin();
                return default;
            }

            if (response.IsSuccessStatusCode)
                return await response.Content.ReadFromJsonAsync<TResponse>(ct);

            LastError = await ReadErrorMessageAsync(response, ct);
            return default;
        }
        catch (Exception ex)
        {
            LastError = ex.Message;
            return default;
        }
    }

    private async Task<TResponse?> PostAsync<TRequest, TResponse>(string url, TRequest body, CancellationToken ct)
    {
        try
        {
            LastError = null;
            await AddAuthHeadersAsync();
            var response = await http.PostAsJsonAsync(url, body, ct);
            if (response.StatusCode == System.Net.HttpStatusCode.Unauthorized)
            {
                NavigateToLogin();
                return default;
            }

            if (response.IsSuccessStatusCode)
                return await response.Content.ReadFromJsonAsync<TResponse>(ct);

            LastError = await ReadErrorMessageAsync(response, ct);
            return default;
        }
        catch (Exception ex)
        {
            LastError = ex.Message;
            return default;
        }
    }

    private async Task<TResponse?> PatchAsync<TRequest, TResponse>(string url, TRequest body, CancellationToken ct)
    {
        try
        {
            LastError = null;
            await AddAuthHeadersAsync();
            var response = await http.PatchAsJsonAsync(url, body, ct);
            if (response.StatusCode == System.Net.HttpStatusCode.Unauthorized)
            {
                NavigateToLogin();
                return default;
            }

            if (response.IsSuccessStatusCode)
                return await response.Content.ReadFromJsonAsync<TResponse>(ct);

            LastError = await ReadErrorMessageAsync(response, ct);
            return default;
        }
        catch (Exception ex)
        {
            LastError = ex.Message;
            return default;
        }
    }

    private async Task<TResponse?> PutAsync<TRequest, TResponse>(string url, TRequest body, CancellationToken ct)
    {
        try
        {
            LastError = null;
            await AddAuthHeadersAsync();
            var response = await http.PutAsJsonAsync(url, body, ct);
            if (response.StatusCode == System.Net.HttpStatusCode.Unauthorized)
            {
                NavigateToLogin();
                return default;
            }

            if (response.IsSuccessStatusCode)
                return await response.Content.ReadFromJsonAsync<TResponse>(ct);

            LastError = await ReadErrorMessageAsync(response, ct);
            return default;
        }
        catch (Exception ex)
        {
            LastError = ex.Message;
            return default;
        }
    }

    private async Task<bool> PostNoContentAsync<TRequest>(string url, TRequest body, CancellationToken ct)
    {
        try
        {
            LastError = null;
            await AddAuthHeadersAsync();
            var response = await http.PostAsJsonAsync(url, body, ct);
            if (response.StatusCode == System.Net.HttpStatusCode.Unauthorized)
            {
                NavigateToLogin();
                return false;
            }

            if (response.IsSuccessStatusCode)
                return true;

            LastError = await ReadErrorMessageAsync(response, ct);
            return false;
        }
        catch (Exception ex)
        {
            LastError = ex.Message;
            return false;
        }
    }

    private async Task<bool> PutNoContentAsync<TRequest>(string url, TRequest body, CancellationToken ct)
    {
        try
        {
            LastError = null;
            await AddAuthHeadersAsync();
            var response = await http.PutAsJsonAsync(url, body, ct);
            if (response.StatusCode == System.Net.HttpStatusCode.Unauthorized)
            {
                NavigateToLogin();
                return false;
            }

            if (response.IsSuccessStatusCode)
                return true;

            LastError = await ReadErrorMessageAsync(response, ct);
            return false;
        }
        catch (Exception ex)
        {
            LastError = ex.Message;
            return false;
        }
    }

    private async Task<bool> PatchNoContentAsync<TRequest>(string url, TRequest body, CancellationToken ct)
    {
        try
        {
            LastError = null;
            await AddAuthHeadersAsync();
            var response = await http.PatchAsJsonAsync(url, body, ct);
            if (response.StatusCode == System.Net.HttpStatusCode.Unauthorized)
            {
                NavigateToLogin();
                return false;
            }

            if (response.IsSuccessStatusCode)
                return true;

            LastError = await ReadErrorMessageAsync(response, ct);
            return false;
        }
        catch (Exception ex)
        {
            LastError = ex.Message;
            return false;
        }
    }

    private async Task<bool> DeleteAsync(string url, CancellationToken ct)
    {
        try
        {
            LastError = null;
            await AddAuthHeadersAsync();
            var response = await http.DeleteAsync(url, ct);
            if (response.StatusCode == System.Net.HttpStatusCode.Unauthorized)
            {
                NavigateToLogin();
                return false;
            }

            if (response.IsSuccessStatusCode)
                return true;

            LastError = await ReadErrorMessageAsync(response, ct);
            return false;
        }
        catch (Exception ex)
        {
            LastError = ex.Message;
            return false;
        }
    }

    private static async Task<string> ReadErrorMessageAsync(HttpResponseMessage response, CancellationToken ct)
    {
        try
        {
            var contentType = response.Content.Headers.ContentType?.MediaType;
            if (string.Equals(contentType, "application/problem+json", StringComparison.OrdinalIgnoreCase) ||
                string.Equals(contentType, "application/json", StringComparison.OrdinalIgnoreCase))
            {
                var problem = await response.Content.ReadFromJsonAsync<ProblemDetailsDto>(ct);
                if (!string.IsNullOrWhiteSpace(problem?.Detail))
                    return problem.Detail;
                if (!string.IsNullOrWhiteSpace(problem?.Title))
                    return problem.Title;
            }

            var text = await response.Content.ReadAsStringAsync(ct);
            if (!string.IsNullOrWhiteSpace(text))
                return text;
        }
        catch
        {
            // Fall through to status-based fallback.
        }

        return $"Request failed with status {(int)response.StatusCode} ({response.ReasonPhrase}).";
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
            ? "/login"
            : "/login";

        nav.NavigateTo(loginPath, forceLoad: true, replace: true);
    }

    public record LoginRequest(string Email, string Password);
    public record RegisterRequest(string FirstName, string LastName, string Email, string Password);
    private sealed record ProblemDetailsDto(string? Title, string? Detail);
    public record TokenResponse(string AccessToken, string RefreshToken, DateTime ExpiresAt,
                                 Guid UserId, Guid TenantId, string Email, string FullName, IList<string> Roles);

    public record BookingDto(Guid Id, Guid SalonId, Guid EmployeeId, IList<Guid> ServiceIds,
                              string ClientName, string ServiceName, string EmployeeName,
                              DateTime StartsAt, DateTime EndsAt, string Status, decimal TotalAmount,
                              bool AdvancePaymentRequired = false, decimal AdvancePaymentAmount = 0,
                              string AdvancePaymentStatus = "NotRequired");

    public record PagedBookingsResult(IList<BookingDto> Items, int TotalCount, int Page, int PageSize)
    {
        public int TotalPages => (int)Math.Ceiling(TotalCount / (double)PageSize);
    };
    public record UpdateBookingStatusRequest(string Status);
    public record CompleteBookingWithNoteRequest(string? StylistNote);
    public record RescheduleBookingRequest(Guid EmployeeId, DateTime StartsAt, DateTime EndsAt);

    public record TimeSlotDto(DateTime Start, DateTime End);

    public record CreateBookingRequest(Guid SalonId, Guid LocationId, Guid ClientId,
                                        Guid EmployeeId, Guid? ServiceId, IList<Guid>? ServiceIds, DateTime StartsAt,
                                        string? Notes, Guid? OfferId = null, Guid? ClientPackageId = null, string? Source = null);

    public record CreatedBookingResponse(Guid Id);

    public record SalonDto(Guid Id, string Name, Guid? MainLocationId);
    public record SalonProfileDto(Guid Id, string Name, string? Description, string? Website,
                                   string? ContactEmail, string? Phone, bool IsActive, IList<SalonLocationDto> Locations,
                                   bool RequiresAdvancePayment = false, decimal AdvancePaymentAmount = 0);
    public record SalonLocationDto(Guid Id, string Name, bool IsMainLocation, string? City, string? Country, decimal? Latitude, decimal? Longitude, IList<WorkingHoursDto>? WorkingHours = null);
    public record WorkingHoursDto(DayOfWeek Day, bool IsOpen, TimeOnly OpensAt, TimeOnly ClosesAt);
    public record SetWorkingHoursRequest(DayOfWeek Day, bool IsOpen, TimeOnly OpensAt, TimeOnly ClosesAt);
    public record UpdateSalonRequest(string Name, string? Description, string? Website,
                                      string? ContactEmail, string? Phone,
                                      bool RequiresAdvancePayment = false, decimal AdvancePaymentAmount = 0);
    public record UpdateLocationCoordinatesRequest(decimal? Latitude, decimal? Longitude);
    public record CreateOfferRequest(Guid EmployeeId, Guid ServiceId, decimal BasePrice, int DurationMinutes);
    public record UpdateOfferRequest(decimal? EffectivePrice);
    public record SalonOfferDto(Guid Id, Guid EmployeeId, string EmployeeName, Guid ServiceId, string ServiceName, string Category, decimal BasePrice, decimal EffectivePrice, int DurationMinutes, bool Active);
    public record EmployeeDto(Guid Id, string FullName, string Role, string? Phone, bool IsActive,
                              IList<EmployeeScheduleDto>? Schedule = null,
                              string? Specialty = null, decimal CommissionPercentage = 0,
                              string EmployeeType = "Employed",
                              bool UsesSalonAdvancePaymentPolicy = true,
                              bool RequiresAdvancePayment = false,
                              decimal AdvancePaymentAmount = 0);
    public record EmployeeScheduleDto(string Day, string StartsAt, string EndsAt);
    public record CreateEmployeeRequest(
        Guid SalonId,
        string FirstName,
        string LastName,
        string? Phone,
        string Specialty,
        string EmployeeType,
        bool CreateDefaultSchedule = true,
        bool SendInviteEmail = false,
        string? InviteEmail = null);
    public record UpdateEmployeeRequest(
        string FirstName,
        string LastName,
        string? Phone,
        string? Specialty = null,
        string? EmployeeType = null,
        decimal? CommissionPercentage = null,
        bool? UseSalonAdvancePaymentPolicy = null,
        bool? RequiresAdvancePayment = null,
        decimal? AdvancePaymentAmount = null);
    public record UpdateEmployeeScheduleRequest(IList<EmployeeScheduleItemRequest> Schedule);
    public record EmployeeScheduleItemRequest(string Day, string StartsAt, string EndsAt, bool IsOff);
    public record HolidayDto(Guid Id, DateOnly Date, string? Note);
    public record AddHolidayRequest(DateOnly Date, string? Note);
    public record EmployeeServicePromotionDto(Guid Id, Guid EmployeeId, Guid ServiceId, string Title, decimal DiscountPercent, DateTime StartsAt, DateTime EndsAt, bool IsActive);
    public record CreateEmployeeServicePromotionRequest(Guid ServiceId, string Title, decimal DiscountPercent, DateTime StartsAt, DateTime EndsAt);
    public record UpdateEmployeeServicePromotionRequest(string Title, decimal DiscountPercent, DateTime StartsAt, DateTime EndsAt, bool IsActive);
    public record ServiceDto(Guid Id, string Name, string Category, int DurationMinutes, decimal Price, bool IsActive);
    public record CreateServiceRequest(Guid SalonId, string Name, string Category, int DurationMinutes,
                                       decimal Price, string? Description, int BufferMinutes);
    public record UpdateServiceRequest(string Name, string Category, int DurationMinutes,
                                       decimal Price, string? Description, int BufferMinutes);
    public record SetStatusRequest(bool IsActive);
    public record BlockedSlotDto(Guid Id, Guid SalonId, Guid? EmployeeId, DateTime StartsAt, DateTime EndsAt, string? Reason);
    public record CreateBlockedSlotRequest(Guid SalonId, Guid? EmployeeId, DateTime StartsAt, DateTime EndsAt, string? Reason);
    public record CreateClientRequest(string FirstName, string LastName, string? Email, string? Phone);
    public record ClientDto(Guid Id, string FullName, string? Email, string? Phone);
    public record ClientListDto(Guid Id, string FullName, string? Email, string? Phone,
                                string VipLevel, int NoShowCount, bool IsBlacklisted);
    public record ClientDetailsDto(
        Guid Id, string FullName, string? Email, string? Phone, string VipLevel,
        int NoShowCount, bool IsBlacklisted, string? BlacklistReason, DateOnly? DateOfBirth,
        IList<ClientNoteDto> Notes, IList<ClientPreferenceDto> Preferences);
    public record ClientNoteDto(Guid Id, Guid AuthorId, string Content, DateTime CreatedAt);
    public record ClientPreferenceDto(string Key, string Value);
    public record ClientExportDto(Guid Id, string FullName, string? Email, string? Phone, string? VipLevel, int NoShowCount, DateTime CreatedAt);
    public record AddClientNoteRequest(string Content);
    public record SetClientPreferenceRequest(string Value);
    public record ClientBookingDto(Guid Id, string ServiceName, string EmployeeName,
                                   DateTime StartsAt, DateTime EndsAt, string Status, decimal TotalAmount,
                                   bool AdvancePaymentRequired = false, decimal AdvancePaymentAmount = 0);

    public record ReportSummaryDto(
        decimal TotalRevenue, int TotalBookings,
        int CompletedCount, int CancelledCount, int NoShowCount, int PendingCount, int ConfirmedCount,
        decimal PreviousPeriodRevenue, decimal? GrowthPercent,
        IList<DailyRevenueDto> DailyRevenue,
        IList<TopServiceDto> TopServices,
        IList<EmployeePerformanceDto>? EmployeePerformance = null);
    public record DailyRevenueDto(DateOnly Date, decimal Revenue, int BookingCount);
    public record TopServiceDto(string ServiceName, int Count, decimal Revenue);
    public record EmployeePerformanceDto(string EmployeeName, int Bookings, int Completed, int NoShows, decimal Revenue);
    public record UpdateClientRequest(string? VipLevel, bool? Blacklist, string? BlacklistReason);
    public record UpdateProfileRequest(string FirstName, string LastName);
    public record IdResponse(Guid Id);
    public record MarketplaceDiscoveryDto(Guid Id, string Name, decimal Score);
    public record MarketplacePromotionDto(Guid Id, Guid SalonId, Guid? ServiceId, string Title, decimal DiscountPercent, DateTime StartsAt, DateTime EndsAt, bool IsPublished);
    public record CreateMarketplacePromotionRequest(Guid SalonId, Guid? ServiceId, string Title, decimal DiscountPercent, DateTime StartsAt, DateTime EndsAt);
    public record LastMinuteSlotDto(Guid Id, string FirstName, string LastName);
    public record WhiteLabelSettingsDto(
        Guid Id, string? LogoUrl, string PrimaryColor, string SecondaryColor, string? CustomDomain,
        bool HideBooknovaBranding, bool SyncMarketplaceBookings, string DefaultCountryCode, string DefaultCurrencyCode, string SupportedLanguagesCsv);
    public record UpdateWhiteLabelSettingsRequest(
        string? LogoUrl, string PrimaryColor, string SecondaryColor, string? CustomDomain,
        bool HideBooknovaBranding, bool SyncMarketplaceBookings, string DefaultCountryCode, string DefaultCurrencyCode, string SupportedLanguagesCsv);
    public record CountryOptionDto(string Code, string Name);
    public record CurrencyOptionDto(string Code, string Name);
    public record LanguageOptionDto(string Code, string Name);
    public record WhiteLabelOptionsDto(IList<CountryOptionDto> Countries, IList<CurrencyOptionDto> Currencies, IList<LanguageOptionDto> Languages);
    public record ReviewDto(Guid Id, Guid BookingId, Guid SalonId, Guid EmployeeId, Guid ClientId, int Rating, string Comment, bool IsVerified, bool IsModerated, bool IsHidden);
    public record CreateReviewRequest(Guid BookingId, int Rating, string Comment);
    public record ReviewCreateResponse(Guid Id, bool IsVerified);
    public record ModerateReviewRequest(bool Hide);
    public record GroupBookingItemRequest(Guid EmployeeId, Guid ClientId, DateTime StartsAt, DateTime EndsAt, decimal PriceAmount, string Currency);
    public record CreateGroupBookingRequest(Guid SalonId, Guid LocationId, string? Notes, List<GroupBookingItemRequest> Items);
    public record GroupBookingResponse(Guid GroupBookingId, int Count);
    public record CreateRecurringTemplateRequest(Guid SalonId, Guid EmployeeId, Guid ClientId, Guid ServiceId, DayOfWeek DayOfWeek, TimeOnly StartTime, int DurationMinutes, int Occurrences);
    public record RecurringTemplateDto(Guid Id, Guid SalonId, Guid EmployeeId, Guid ClientId, Guid ServiceId, DayOfWeek DayOfWeek, TimeOnly StartTime, int DurationMinutes, int Occurrences);
    public record CreateFamilyMemberRequest(Guid ClientId, string Name, string Relation);
    public record FamilyMemberDto(Guid Id, Guid ClientId, string Name, string Relation);
    public record CreateWaitlistEntryRequest(Guid SalonId, Guid? EmployeeId, Guid? ServiceId, Guid ClientId, DateOnly Date);
    public record WaitlistEntryDto(Guid Id, Guid SalonId, Guid? EmployeeId, Guid? ServiceId, Guid ClientId, DateOnly Date, bool IsNotified, bool IsAccepted);
    public record WaitlistClaimTokenDto(string Token, DateTime ExpiresAtUtc);
    public record WaitlistClaimRequest(string Token);
    public record WaitlistClaimResultDto(Guid WaitlistEntryId, bool Accepted, DateTime AcceptedAtUtc);
    public record CreateQueueEntryRequest(Guid SalonId, Guid ClientId, Guid? ServiceId);
    public record QueueEntryCreateResponse(Guid Id, int Position);
    public record QueueEntryDto(Guid Id, Guid SalonId, Guid ClientId, Guid? ServiceId, int Position, DateTime JoinedAt, bool Served);
    public record CreateLoyaltyWalletRequest(Guid ClientId, string ReferralCode, string? UsedReferralCode = null);
    public record AddPointsRequest(int Points);
    public record RedeemRewardRequest(int Cost, string RewardTitle);
    public record LoyaltyWalletDto(Guid Id, Guid ClientId, int Points, decimal CashbackBalance, string ReferralCode);
    public record CreateReferralRequest(Guid ReferrerClientId, Guid ReferredClientId, int RewardPoints);
    public record ReferralRecordDto(Guid Id, Guid ReferrerClientId, Guid ReferredClientId, int RewardPoints, DateTime CreatedAt);
    public record RebookingCandidateDto(Guid ClientId, string ClientName, DateTime LastVisit);
    public record AdminDashboardDto(int Tenants, int Suspended, int Countries);
    public record ModerateTenantRequest(bool IsSuspended, string? Reason);
    public record UpsertCountryTaxRequest(string CountryCode, string CountryName, string CurrencyCode, decimal TaxPercent, bool IsActive);
    public record CountryTaxSettingDto(Guid Id, string CountryCode, string CountryName, string CurrencyCode, decimal TaxPercent, bool IsActive);
    public record TenantItemDto(Guid Id, string Name, string Slug);
    private record ForgotPasswordRequest(string Email);
    private record ResetPasswordRequest(string Email, string Token, string NewPassword);

    public record CampaignDto(Guid Id, string Name, string Type, string TargetSegment, string Status,
                               string? SubjectLine, string Body, int TotalRecipients, int TotalSent,
                               DateTime? ScheduledAt, DateTime? SentAt, DateTime CreatedAt);
    public record CreateCampaignRequest(string Name, string Type, string TargetSegment,
                                         string? SubjectLine, string Body, DateTime? ScheduledAt);

    // ── Client portal ─────────────────────────────────────────────────────────

    // ── Notifications ─────────────────────────────────────────────────────────

    public async Task<IList<NotificationDto>?> GetNotificationsAsync(Guid clientId, CancellationToken ct = default) =>
        await GetAsync<IList<NotificationDto>>($"/api/notifications?clientId={clientId}", ct);

    public async Task<bool> MarkNotificationReadAsync(Guid id, CancellationToken ct = default) =>
        await PostNoContentAsync($"/api/notifications/{id}/read", new { }, ct);

    public async Task<bool> MarkAllNotificationsReadAsync(Guid clientId, CancellationToken ct = default) =>
        await PostNoContentAsync($"/api/notifications/read-all?clientId={clientId}", new { }, ct);

    public async Task<NotificationPreferencesDto?> GetNotificationPreferencesAsync(Guid clientId, CancellationToken ct = default) =>
        await GetAsync<NotificationPreferencesDto>($"/api/notifications/preferences?clientId={clientId}", ct);

    public async Task<NotificationPreferencesDto?> UpdateNotificationPreferencesAsync(UpdateNotificationPreferencesRequest request, CancellationToken ct = default) =>
        await PutAsync<UpdateNotificationPreferencesRequest, NotificationPreferencesDto>("/api/notifications/preferences", request, ct);

    public async Task<bool> RegisterDeviceTokenAsync(string token, string platform, CancellationToken ct = default) =>
        await PostNoContentAsync("/api/notifications/device-token", new { Token = token, Platform = platform }, ct);

    public async Task<bool> UnregisterDeviceTokenAsync(string token, CancellationToken ct = default) =>
        await PostNoContentAsync("/api/notifications/device-token/unregister", new { Token = token }, ct);

    public async Task<Dictionary<string, bool>?> GetAdminNotifPrefsAsync(CancellationToken ct = default) =>
        await GetAsync<Dictionary<string, bool>>("/api/notifications/admin-prefs", ct);

    public async Task<bool> SaveAdminNotifPrefsAsync(Dictionary<string, bool> prefs, CancellationToken ct = default) =>
        await PutNoContentAsync("/api/notifications/admin-prefs", prefs, ct);

    public async Task<RunReminderResultDto?> RunReminderSchedulerAsync(CancellationToken ct = default) =>
        await PostAsync<object, RunReminderResultDto>("/api/notifications/reminders/run", new { }, ct);

    public async Task<IList<ReminderRunDto>?> GetReminderRunsAsync(CancellationToken ct = default) =>
        await GetAsync<IList<ReminderRunDto>>("/api/notifications/reminders/runs", ct);

    public async Task<ImportSessionDto?> CreateImportSessionAsync(CreateImportSessionRequest request, CancellationToken ct = default) =>
        await PostAsync<CreateImportSessionRequest, ImportSessionDto>("/api/import-migration/sessions", request, ct);

    public async Task<ImportSessionDto?> UploadImportSessionFileAsync(string fileName, byte[] content, string contentType = "text/csv", CancellationToken ct = default)
    {
        try
        {
            LastError = null;
            await AddAuthHeadersAsync();
            using var form = new MultipartFormDataContent();
            using var fileContent = new ByteArrayContent(content);
            fileContent.Headers.ContentType = new MediaTypeHeaderValue(contentType);
            form.Add(fileContent, "file", fileName);
            var res = await http.PostAsync("/api/import-migration/sessions/upload", form, ct);
            if (res.StatusCode == System.Net.HttpStatusCode.Unauthorized)
            {
                nav.NavigateTo("/login", forceLoad: true);
                return null;
            }
            if (!res.IsSuccessStatusCode)
            {
                LastError = await ReadErrorMessageAsync(res, ct);
                return null;
            }
            return await res.Content.ReadFromJsonAsync<ImportSessionDto>(cancellationToken: ct);
        }
        catch (Exception ex)
        {
            LastError = ex.Message;
            return null;
        }
    }

    public async Task<ImportSessionDto?> GetImportSessionAsync(Guid sessionId, CancellationToken ct = default) =>
        await GetAsync<ImportSessionDto>($"/api/import-migration/sessions/{sessionId}", ct);

    public async Task<ImportConfirmResultDto?> ConfirmImportSessionAsync(Guid sessionId, CancellationToken ct = default) =>
        await PostAsync<object, ImportConfirmResultDto>($"/api/import-migration/sessions/{sessionId}/confirm", new { }, ct);

    public async Task<bool> RollbackImportSessionAsync(Guid sessionId, CancellationToken ct = default) =>
        await PostNoContentAsync($"/api/import-migration/sessions/{sessionId}/rollback", new { }, ct);

    public async Task<IList<ClientPackageDto>?> GetClientPackagesAsync(Guid clientId, CancellationToken ct = default) =>
        await GetAsync<IList<ClientPackageDto>>($"/api/packages/client/{clientId}", ct);

    public async Task<ClientPackageDto?> CreateClientPackageAsync(CreateClientPackageRequest request, CancellationToken ct = default) =>
        await PostAsync<CreateClientPackageRequest, ClientPackageDto>("/api/packages", request, ct);

    public async Task<bool> FreezeClientPackageAsync(Guid packageId, FreezeClientPackageRequest request, CancellationToken ct = default) =>
        await PostNoContentAsync($"/api/packages/{packageId}/freeze", request, ct);

    public async Task<bool> UpdateClientPackageFreezeAsync(Guid packageId, Guid freezePeriodId, FreezeClientPackageRequest request, CancellationToken ct = default) =>
        await PatchNoContentAsync($"/api/packages/{packageId}/freeze/{freezePeriodId}", request, ct);

    public async Task<bool> CancelClientPackageFreezeAsync(Guid packageId, Guid freezePeriodId, CancellationToken ct = default) =>
        await DeleteAsync($"/api/packages/{packageId}/freeze/{freezePeriodId}", ct);

    // ── Client portal ─────────────────────────────────────────────────────────

    public async Task<IList<MyBookingDto>?> GetMyBookingsAsync(CancellationToken ct = default) =>
        await GetAsync<IList<MyBookingDto>>("api/client/my-bookings", ct);

    public async Task<ClientProfileDto?> GetClientProfileAsync(CancellationToken ct = default) =>
        await GetAsync<ClientProfileDto>("api/client/profile", ct);

    public async Task<IList<ClientDiscoverySalonDto>?> GetClientDiscoveryAsync(CancellationToken ct = default) =>
        await GetAsync<IList<ClientDiscoverySalonDto>>("api/client/discovery", ct);

    public async Task<IList<Guid>?> GetReviewedBookingIdsAsync(CancellationToken ct = default) =>
        await GetAsync<IList<Guid>>("api/client/reviewed-bookings", ct);

    public record MyBookingDto(Guid Id, string ServiceName, string EmployeeName, string SalonName,
        DateTime StartsAt, DateTime EndsAt, string Status, decimal TotalAmount,
        bool AdvancePaymentRequired = false, decimal AdvancePaymentAmount = 0,
        Guid? EmployeeId = null, Guid? LocationId = null, IList<Guid>? ServiceIds = null, string? LocationCity = null);

    public record ClientProfileDto(string? Email, Guid? UserId, Guid? ClientId);
    public record ClientDiscoverySalonDto(
        Guid Id,
        string Name,
        string? ImageUrl,
        IList<ClientDiscoveryLocationDto> Locations,
        IList<ClientDiscoveryServiceDto> Services,
        int ReviewCount,
        decimal AverageRating,
        IList<string>? Amenities,
        IList<string>? Languages,
        bool HasAvailabilityToday,
        bool HasAvailabilityNow);
    public record ClientDiscoveryLocationDto(Guid Id, string Name, bool IsMainLocation, string? City, string? Country, decimal? Latitude, decimal? Longitude, IList<WorkingHoursDto>? WorkingHours = null);
    public record ClientDiscoveryServiceDto(Guid Id, string Name, string Category, int DurationMinutes, decimal Price);

    public record NotificationDto(Guid Id, Guid ClientId, string Type, string Title, string Body, bool IsRead, DateTime CreatedAt);
    public record NotificationPreferencesDto(Guid ClientId, bool EmailEnabled, bool SmsEnabled, bool PushEnabled);
    public record UpdateNotificationPreferencesRequest(Guid ClientId, bool EmailEnabled, bool SmsEnabled, bool PushEnabled);
    public record RunReminderResultDto(int Created, DateTime ExecutedAtUtc);
    public record ReminderRunDto(DateTime StartedAtUtc, DateTime ExecutedAtUtc, int Created);
    public record CreateImportSessionRequest(string FileName, string Content);
    public record ImportRowDto(int RowNumber, string ClientName, string Email, string Phone, string ServiceName, string Date, string Notes);
    public record ImportSessionDto(
        Guid Id,
        Guid TenantId,
        string FileName,
        int TotalRows,
        int InvalidRows,
        int WarningCount,
        string Status,
        DateTime CreatedAt,
        IList<string> Warnings,
        IList<string> Errors,
        IList<ImportRowDto> Rows);
    public record ImportConfirmResultDto(Guid SessionId, int ImportedRows, int SkippedRows, DateTime ImportedAt);
    public record ClientPackageDto(Guid Id, Guid ClientId, Guid SalonId, Guid ServiceId, string Title, int TotalSessions, int ReservedSessions, int ConsumedSessions, int RemainingSessions, DateOnly ValidFrom, DateOnly ValidUntil, DateOnly EffectiveValidUntil, bool IsActive, IList<PackageFreezePeriodDto>? FreezePeriods = null);
    public record PackageFreezePeriodDto(Guid Id, DateOnly StartsOn, DateOnly EndsOn, string? Reason);
    public record CreateClientPackageRequest(Guid ClientId, Guid SalonId, Guid ServiceId, string Title, int TotalSessions, int ValidityDays);
    public record FreezeClientPackageRequest(DateOnly StartsOn, DateOnly EndsOn, string? Reason);

    // Audit Log DTOs
    public record AuditLogDto(Guid Id, Guid? UserId, string? UserEmail, string Action, string EntityType, string EntityId, string? OldValues, string? NewValues, string? IpAddress, DateTime OccurredAt);

    // Subscription DTOs
    public record SubscriptionDto(string Plan, DateTime? ExpiresAt, bool IsActive, IList<PlanFeatureDto> Features);
    public record PlanFeatureDto(string Label, bool Included);

    // Academy DTOs
    public record AcademyCourseDto(
        Guid Id, Guid SalonId, string Title, string TrainerName,
        DateTime StartAtUtc, DateTime EndAtUtc, int Capacity, decimal Price,
        decimal DepositAmount, string EnrollmentMode, string Visibility, bool IsActive);
    public record CreateAcademyCourseRequest(
        Guid SalonId, string Title, string Description, string TrainerName, string Location,
        int DeliveryMode, DateTime StartAtUtc, DateTime EndAtUtc, int Capacity, decimal Price,
        decimal DepositAmount, string Curriculum, string RequiredDocumentsCsv,
        int EnrollmentMode, int Visibility, string CancellationPolicy, bool CertificateEnabled);
    public record UpdateAcademyCourseRequest(
        string Title, string Description, string TrainerName, string Location,
        int DeliveryMode, DateTime StartAtUtc, DateTime EndAtUtc, int Capacity, decimal Price,
        decimal DepositAmount, string Curriculum, string RequiredDocumentsCsv,
        int EnrollmentMode, int Visibility, string CancellationPolicy, bool CertificateEnabled, bool IsActive);
    public record AcademyEnrollmentDto(
        Guid Id, Guid CourseId, Guid ClientId, string FirstName, string LastName,
        string Email, string Status, decimal AmountDue, decimal AmountPaid, DateTime CreatedAt);
    public record AcademyDirectEnrollRequest(
        Guid ClientId, string FirstName, string LastName, string Email, string Phone,
        bool PayFullAmount, string PaymentMethod, string? PaymentReference);
    public record CreateAcademyApplicationRequest(
        Guid ClientId, string FirstName, string LastName, string Email, string Phone);
    public record AcademyReviewRequest(int Decision, string? Note, DateTime? PaymentDueAtUtc);
    public record AcademyRegisterPaymentRequest(decimal Amount, string PaymentMethod, string? PaymentReference);
    public record AcademyEnrollmentStatusResponse(Guid Id, string Status);
    public record AcademyPaymentResponse(Guid Id, string Status, decimal AmountPaid, decimal AmountDue);
}
