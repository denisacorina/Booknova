# Booknova UI ↔ API Audit

Audited: 2026-05-24  
Scope: Every Blazor page and component in `SharedUI`, all API endpoints, all FluentValidation validators, and the `BooknovaApiClient` transport layer.

---

## Summary

The app has a solid structural foundation — Ardalis.Result pattern throughout the application layer, `MudAlert` error display in every dialog, snackbar feedback on success/failure in standalone pages. However, there are **two systemic bugs** that affect every user-facing action, and a handful of targeted gaps.

| Severity | Count | Category |
|----------|-------|----------|
| 🔴 Critical | 2 | Wrong URL, error body never read |
| 🟠 High | 2 | Silent failure, missing validators |
| 🟡 Medium | 3 | Generic messages, fake save, missing secondary validators |

---

## 🔴 Critical Issues

### 1. Registration is completely broken — wrong API URL

**File:** [src/Booknova.SharedUI/Services/BooknovaApiClient.cs:30](src/Booknova.SharedUI/Services/BooknovaApiClient.cs#L30)

```csharp
// Line 30 — WRONG
await PostAsync<RegisterRequest, TokenResponse>("/api/auth5", ...);
// Should be:
await PostAsync<RegisterRequest, TokenResponse>("/api/auth/register", ...);
```

Every registration attempt (from [Register.razor:276](src/Booknova.SharedUI/Pages/Register.razor#L276)) hits `/api/auth5` which returns 404. The user sees `_error = result.Error` — a generic "unknown" message. **Registration does not work at all.**

---

### 2. API error details are silently discarded — UI never learns *why* something failed

**File:** [src/Booknova.SharedUI/Services/BooknovaApiClient.cs:476](src/Booknova.SharedUI/Services/BooknovaApiClient.cs#L476)

Every HTTP helper (`GetAsync`, `PostAsync`, `PatchAsync`, `PostNoContentAsync`, etc.) follows this pattern:

```csharp
return response.IsSuccessStatusCode
    ? await response.Content.ReadFromJsonAsync<TResponse>(ct)
    : default;   // ← 400/409/422/500 all collapse to null/false; body never read
```

When the server returns validation errors (400), conflicts (409), or domain rule violations (422) — the `ProblemDetails` response body is **thrown away**. The caller gets `null` or `false`, with no reason attached.

**Impact:** Every dialog and page in the app shows only a hard-coded fallback string when something goes wrong. The real server error (e.g. "Client is blacklisted", "Slot already taken", "Minimum 8 character password") is never shown.

**Fix:** Add an overload that returns `(bool Success, string? Error)` by reading the response body on failure. Key helper to fix first:

```csharp
private async Task<(bool Success, string? Error)> PostNoContentWithErrorAsync<T>(
    string url, T body, CancellationToken ct)
{
    try
    {
        await AddAuthHeadersAsync();
        var response = await http.PostAsJsonAsync(url, body, ct);
        if (response.StatusCode == HttpStatusCode.Unauthorized) { NavigateToLogin(); return (false, null); }
        if (response.IsSuccessStatusCode) return (true, null);
        var problem = await response.Content.ReadFromJsonAsync<ProblemDetailsDto>(ct);
        return (false, problem?.Detail ?? problem?.Title ?? "Request failed.");
    }
    catch { return (false, "Network error."); }
}
private record ProblemDetailsDto(string? Title, string? Detail, int? Status);
```

---

## 🟠 High Issues

### 3. QuickConfirm / QuickComplete silently fail — no feedback to user

**File:** [src/Booknova.SharedUI/Pages/Bookings.razor:338](src/Booknova.SharedUI/Pages/Bookings.razor#L338)

```csharp
// Lines 338–364 — no else branch on either method
if (await Api.UpdateBookingStatusAsync(booking.Id, "Confirmed"))
{
    Snackbar.Add("Booking confirmed.", Severity.Success);
    await LoadBookingsAsync();
}
// ← silent failure: spinner stops, nothing happens, user doesn't know it failed
```

Same pattern in `QuickCompleteAsync` (line 352). Fix: add `else { Snackbar.Add("Could not confirm booking.", Severity.Error); }` to both methods.

---

### 4. Missing validators — `UpdateClient` and `UpdateService` bypass validation entirely

Commands exist with handlers, but no `AbstractValidator<T>` class — the MediatR pipeline validation behavior is skipped for these two commands.

| Command | Folder | Missing file |
|---------|--------|-------------|
| `UpdateClientCommand` | [src/Booknova.Application/Clients/Commands/UpdateClient/](src/Booknova.Application/Clients/Commands/UpdateClient/) | `UpdateClientCommandValidator.cs` |
| `UpdateServiceCommand` | [src/Booknova.Application/Services/Commands/UpdateService/](src/Booknova.Application/Services/Commands/UpdateService/) | `UpdateServiceCommandValidator.cs` |

`UpdateClientCommand` accepts `VipLevel` and `BlacklistReason` with no format/length validation. `UpdateServiceCommand` accepts `Name`, `DurationMinutes`, `Price`, `BufferMinutes` with no range constraints — a price of -1 or duration of 0 can reach the domain.

---

## 🟡 Medium Issues

### 5. Generic error messages — server validation details never surfaced

Because of issue #2 (error body never read), all error strings in dialogs are hard-coded. The pattern is consistent but uninformative.

| Component | File | Hard-coded error string |
|-----------|------|------------------------|
| NewClientDialog | [NewClientDialog.razor:106](src/Booknova.SharedUI/Components/NewClientDialog.razor#L106) | "Client could not be created. Check for duplicate email or invalid values." |
| NewEmployeeDialog | [NewEmployeeDialog.razor:159](src/Booknova.SharedUI/Components/NewEmployeeDialog.razor#L159) | "Employee could not be created. Check the API and validation rules." |
| NewServiceDialog | [NewServiceDialog.razor:150](src/Booknova.SharedUI/Components/NewServiceDialog.razor#L150) | "Service could not be saved. Check the API and validation rules." |
| NewBookingDialog | [NewBookingDialog.razor:865](src/Booknova.SharedUI/Components/NewBookingDialog.razor#L865) | "Booking could not be created. The slot may no longer be available." |
| BookingDetailsDialog | [BookingDetailsDialog.razor:247](src/Booknova.SharedUI/Components/BookingDetailsDialog.razor#L247) | "Status could not be updated." |
| ClientDetailDialog | [ClientDetailDialog.razor:276](src/Booknova.SharedUI/Components/ClientDetailDialog.razor#L276) | "Could not update VIP level." / "Could not blacklist client." |

These all become accurate once issue #2 is fixed and the error detail is forwarded.

---

### 6. Consent preferences "Save" does not call the API — changes are lost on refresh

**File:** [src/Booknova.SharedUI/Pages/Settings.razor:1015](src/Booknova.SharedUI/Pages/Settings.razor#L1015)

```csharp
private Task SaveConsentsAsync()
{
    _isSavingConsents = true;
    // Persisting to local state only — backend consent endpoint can be added later
    _isSavingConsents = false;
    Snackbar.Add("Consent preferences saved.", Severity.Success);  // ← lies: not saved
    return Task.CompletedTask;
}
```

The snackbar says "Consent preferences saved" but nothing is persisted. The GDPR consent preferences section is a stub.

---

### 7. Missing validators for secondary commands

These commands have handlers but no validator:

| Command | Gap |
|---------|-----|
| `AddClientNote` | No max length on note text (can submit empty after UI guard bypass) |
| `DeleteClientAccount` | No guard validation |

---

## What IS Working Well

| Area | Status |
|------|--------|
| **Booking creation** | `CreateBookingCommandValidator` — 7 rules (future date, required IDs, notes max 1000 chars) |
| **UpdateBookingStatus** | `UpdateBookingStatusCommandValidator` exists — allows only `Confirmed`, `Completed`, `NoShow` |
| **RescheduleBooking** | `RescheduleBookingCommandValidator` exists — EmployeeId, future StartsAt, EndsAt > StartsAt |
| **CreateEmployee** | Full validator — all fields, enum type, conditional invite email |
| **UpdateEmployee** | `UpdateEmployeeCommandValidator` exists |
| **CreateService** | Full validator — duration 5–480, price 0–100 000, buffer 0–120 |
| **CreateSalon** | `CreateSalonCommandValidator` exists |
| **UpdateSalon** | `UpdateSalonCommandValidator` exists |
| **Login** | `LoginCommandValidator` exists |
| **Register (server-side)** | `RegisterUserCommandValidator` exists (URL broken on client-side) |
| **ForgotPassword / ResetPassword** | Both validators exist |
| **BookingDetailsDialog** | All 6 actions (Confirm, Start, Complete, NoShow, Cancel, Reschedule) show `_error` via `MudAlert` |
| **Calendar drag-drop** | Reschedule and resize both show `_errorMessage` via `MudAlert`; success reloads |
| **Settings** | All 5 save buttons use snackbar for success and error; notification prefs use `MudAlert` |
| **ClientDetailDialog** | VIP, blacklist, add note, save preference — all show `_error` via `MudAlert` |
| **EmployeeDetailDialog** | Save, toggle status, add/remove holiday, promotions — all show `_error` via `MudAlert` |
| **ClientBook (portal)** | `_error` + `_promoError` both displayed via `MudAlert`; slot-exhausted and waitlist states handled |
| **AdvancedBooking** | Group booking, recurring, family member, waitlist, queue — all snackbar on success/failure |
| **Marketing campaigns** | Create and cancel both snackbar on success/failure |
| **Auth 401 handling** | All HTTP helpers redirect to `/login` on 401 |
| **Cancel booking** | Uses `ConfirmDialog` before API call |
| **Bookings page load** | catch → `_errorMessage` via `MudAlert` |

---

## Full Button / Endpoint Matrix

### Auth

| UI Button | Page | API call | Validator | Error shown |
|-----------|------|----------|-----------|-------------|
| Create account | [Register.razor:177](src/Booknova.SharedUI/Pages/Register.razor#L177) | `POST /api/auth5` ← **WRONG URL** | ✅ server-side | ✅ `_error` MudAlert (always fails) |
| Sign in | [Login.razor](src/Booknova.SharedUI/Pages/Login.razor) | `POST /api/auth/login` | ✅ | ✅ `_error` MudAlert |
| Forgot password | [ForgotPassword.razor](src/Booknova.SharedUI/Pages/ForgotPassword.razor) | `POST /api/auth/forgot-password` | ✅ | ✅ |
| Reset password | [ResetPassword.razor](src/Booknova.SharedUI/Pages/ResetPassword.razor) | `POST /api/auth/reset-password` | ✅ | ✅ |
| Google / Apple login | [Register.razor:197](src/Booknova.SharedUI/Pages/Register.razor#L197) | `GET /api/auth/external/{provider}` | ✅ | ✅ |

### Bookings

| UI Button | API call | Validator | Error shown |
|-----------|----------|-----------|-------------|
| New booking (3-step dialog) | `POST /api/bookings` | ✅ `CreateBookingCommandValidator` | ✅ `_formError` MudAlert (generic text) |
| Quick Confirm (row button) | `POST /api/bookings/{id}/status` | ✅ | ❌ **Silent failure** |
| Quick Complete (row button) | `POST /api/bookings/{id}/status` | ✅ | ❌ **Silent failure** |
| Confirm (detail dialog) | `POST /api/bookings/{id}/status` | ✅ | ✅ `_error` MudAlert |
| Start | `POST /api/bookings/{id}/start` | — | ✅ `_error` MudAlert |
| Complete | `POST /api/bookings/{id}/complete-with-note` | — | ✅ `_error` MudAlert |
| No-show | `POST /api/bookings/{id}/status` | ✅ | ✅ `_error` MudAlert |
| Cancel booking | `DELETE /api/bookings/{id}` | — | ✅ `_error` MudAlert + `ConfirmDialog` |
| Reschedule (save) | `PATCH /api/bookings/{id}/reschedule` | ✅ `RescheduleBookingCommandValidator` | ✅ `_rescheduleError` inline |
| Mark paid | `POST /api/bookings/{id}/mark-paid` | — | ✅ `_error` MudAlert |
| Join waitlist | `POST /api/advanced-booking/waitlist` | — | ✅ `_formError` MudAlert |
| Calendar drag-drop reschedule | `PATCH /api/bookings/{id}/reschedule` | ✅ | ✅ `_errorMessage` MudAlert |
| Calendar resize | `PATCH /api/bookings/{id}/reschedule` | ✅ | ✅ `_errorMessage` MudAlert |

### Clients

| UI Button | API call | Validator | Error shown |
|-----------|----------|-----------|-------------|
| Add client (dialog) | `POST /api/clients` | ✅ `CreateClientCommandValidator` | ✅ `_error` MudAlert (generic) |
| Set VIP level | `PATCH /api/clients/{id}` | ❌ **Missing** | ✅ `_error` MudAlert |
| Blacklist / unblacklist | `PATCH /api/clients/{id}` | ❌ **Missing** | ✅ `_error` MudAlert |
| Add note | `POST /api/clients/{id}/notes` | ❌ No validator | ✅ `_error` MudAlert |
| Save preference | `PUT /api/clients/{id}/preferences/{key}` | — | ✅ `_error` MudAlert |
| Delete account | `DELETE /api/clients/{id}/account` | — | ✅ snackbar |

### Employees

| UI Button | API call | Validator | Error shown |
|-----------|----------|-----------|-------------|
| Create employee (dialog) | `POST /api/employees` | ✅ `CreateEmployeeCommandValidator` | ✅ `_error` MudAlert (generic) |
| Save changes (detail dialog) | `PATCH /api/employees/{id}` + `PUT /api/employees/{id}/schedule` | ✅ `UpdateEmployeeCommandValidator` + `UpdateEmployeeScheduleCommandValidator` | ✅ `_error` MudAlert |
| Activate / Deactivate | `POST /api/employees/{id}/status` | ✅ `SetEmployeeStatusCommandValidator` | ✅ `_error` MudAlert |
| Add holiday | `POST /api/employees/{id}/holidays` | ✅ `AddEmployeeHolidayCommandValidator` | ✅ `_error` MudAlert |
| Remove holiday | `DELETE /api/employees/{id}/holidays/{id}` | ✅ `RemoveEmployeeHolidayCommandValidator` | ✅ `_error` MudAlert |
| Create promotion | `POST /api/employees/{id}/promotions` | ✅ `CreateEmployeePromotionCommandValidator` | ✅ `_error` MudAlert |
| Update/delete promotion | `PATCH`/`DELETE /api/employees/{id}/promotions/{id}` | ✅ `UpdateEmployeePromotionCommandValidator` | ✅ `_error` MudAlert |

### Services

| UI Button | API call | Validator | Error shown |
|-----------|----------|-----------|-------------|
| Create service (dialog) | `POST /api/services` | ✅ `CreateServiceCommandValidator` | ✅ `_error` MudAlert (generic) |
| Save service / Edit service (same dialog) | `PATCH /api/services/{id}` | ❌ **Missing** | ✅ `_error` MudAlert (generic) |
| Toggle active/inactive | `POST /api/services/{id}/status` | ✅ `SetServiceStatusCommandValidator` | ✅ snackbar |

### Settings

| UI Button | API call | Validator | Error shown |
|-----------|----------|-----------|-------------|
| Save salon profile | `PATCH /api/salons/{id}` + `PATCH .../coordinates` | ✅ `UpdateSalonCommandValidator` | ✅ snackbar |
| Save working hours | `PUT /api/salons/{id}/locations/{id}/working-hours` | — | ✅ snackbar |
| Save account profile | `PATCH /api/auth/me` | — | ✅ snackbar |
| Save notification preferences | `POST /api/notifications/admin-preferences` | — | ✅ `_notifPrefsError` MudAlert |
| Run reminders now | `POST /api/notifications/reminders/run` | — | ✅ snackbar |
| Save consent preferences | **No API call** ← **Fake save** | — | ✅ snackbar (misleading success) |
| Export data | `GET /api/clients/{id}/export` | — | ✅ snackbar |
| Delete account | `DELETE /api/clients/{id}/account` | — | ✅ snackbar + type-to-confirm |
| Sign out | — | — | ✅ redirects to `/login` |

### Marketing

| UI Button | API call | Validator | Error shown |
|-----------|----------|-----------|-------------|
| Create campaign | `POST /api/campaigns` | ✅ `CreateCampaignCommandValidator` | ✅ snackbar |
| Cancel campaign | `DELETE /api/campaigns/{id}` | — | ✅ snackbar |

### Advanced Booking

| UI Button | API call | Error shown |
|-----------|----------|-------------|
| Create group booking | `POST /api/advanced-booking/group` | ✅ snackbar |
| Create recurring template | `POST /api/advanced-booking/recurring` | ✅ snackbar |
| Delete recurring template | `DELETE /api/advanced-booking/recurring/{id}` | ✅ snackbar |
| Add family member | `POST /api/advanced-booking/family-members` | ✅ snackbar |
| Remove family member | `DELETE /api/advanced-booking/family-members/{id}` | ✅ snackbar |
| Join waitlist | `POST /api/advanced-booking/waitlist` | ✅ snackbar |
| Remove from waitlist | `DELETE /api/advanced-booking/waitlist/{id}` | ✅ snackbar |
| Add to queue | `POST /api/advanced-booking/queue` | ✅ snackbar |
| Serve queue | `POST /api/advanced-booking/queue/{id}/serve` | ✅ snackbar |

### Client Portal (ClientBook.razor)

| UI Button | API call | Error shown |
|-----------|----------|-------------|
| Confirm booking | `POST /api/bookings` | ✅ `_error` MudAlert |
| Join waitlist | `POST /api/advanced-booking/waitlist` | ✅ `_error` MudAlert |
| Apply promo code | (local validation only) | ✅ `_promoError` inline |
| Claim waitlist slot | `POST /api/advanced-booking/waitlist/{id}/claim` | ✅ `_waitlistMessage` inline |

### Reports, Loyalty, Academy, WhiteLabel, Admin, Marketplace

All primarily read-only. Mutation buttons (redeem loyalty points, create academy course, moderate review, etc.) follow the same snackbar pattern as AdvancedBooking — success and failure both surfaced. No additional gaps found.

---

## Fix Roadmap (priority order)

### Fix 1 — Wrong register URL (5 min)
[BooknovaApiClient.cs:30](src/Booknova.SharedUI/Services/BooknovaApiClient.cs#L30) — change `/api/auth5` → `/api/auth/register`.

### Fix 2 — Read error body in API client helpers (2–4 hours)
[BooknovaApiClient.cs:495](src/Booknova.SharedUI/Services/BooknovaApiClient.cs#L495) — add `(bool, string?)` overloads that read `ProblemDetails` on non-2xx responses. Update call sites in dialogs to forward the detail string to `_error`.

### Fix 3 — Add error snackbar to QuickConfirm/QuickComplete (10 min)
[Bookings.razor:338](src/Booknova.SharedUI/Pages/Bookings.razor#L338) — add `else { Snackbar.Add("...", Severity.Error); }` after each success block.

### Fix 4 — Create `UpdateClientCommandValidator` (15 min)
`src/Booknova.Application/Clients/Commands/UpdateClient/UpdateClientCommandValidator.cs`

```csharp
public sealed class UpdateClientCommandValidator : AbstractValidator<UpdateClientCommand>
{
    public UpdateClientCommandValidator()
    {
        RuleFor(x => x.ClientId).NotEmpty();
        When(x => x.BlacklistReason is not null, () =>
            RuleFor(x => x.BlacklistReason).MaximumLength(500));
        When(x => x.VipLevel is not null, () =>
            RuleFor(x => x.VipLevel).IsInEnum());
    }
}
```

### Fix 5 — Create `UpdateServiceCommandValidator` (15 min)
`src/Booknova.Application/Services/Commands/UpdateService/UpdateServiceCommandValidator.cs`

```csharp
public sealed class UpdateServiceCommandValidator : AbstractValidator<UpdateServiceCommand>
{
    public UpdateServiceCommandValidator()
    {
        RuleFor(x => x.ServiceId).NotEmpty();
        When(x => x.Name is not null, () =>
            RuleFor(x => x.Name).NotEmpty().MaximumLength(150));
        When(x => x.DurationMinutes is not null, () =>
            RuleFor(x => x.DurationMinutes).InclusiveBetween(5, 480));
        When(x => x.Price is not null, () =>
            RuleFor(x => x.Price).InclusiveBetween(0, 100_000));
        When(x => x.BufferMinutes is not null, () =>
            RuleFor(x => x.BufferMinutes).InclusiveBetween(0, 120));
    }
}
```

### Fix 6 — Wire consent preferences to API or remove misleading success message (30 min)
[Settings.razor:1015](src/Booknova.SharedUI/Pages/Settings.razor#L1015) — either implement `SaveConsentPrefsAsync` in the API client and wire it, or show a "not yet available" state instead of a success snackbar.
