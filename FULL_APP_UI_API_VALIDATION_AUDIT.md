# Full App UI/API Wiring and Validation Audit

Date: 2026-05-24
Scope: `src/Booknova.SharedUI` pages/components, `BooknovaApiClient`, API endpoint mappings in `src/Booknova.Api/Endpoints`, and command validators in `src/Booknova.Application`.
Method: static code audit (no end-to-end runtime replay of every button click).

## Executive Summary

The app has broad API wiring coverage and many actions are correctly connected. However, there are 4 high-impact gaps that prevent reliable user feedback and one auth flow from working.

- Critical: 2
- High: 2
- Medium: 2

## What Is Correctly Wired

- API endpoint coverage is broad and consistent: `BooknovaApiClient` methods map to existing endpoint routes in `AuthEndpoints`, `BookingEndpoints`, `ClientEndpoints`, `ServiceEndpoints`, `SalonEndpoints`, `NotificationEndpoints`.
- Validation pipeline exists globally via MediatR behavior (`ValidationBehavior`) and many core commands already have validators.
- Most dialogs/pages show failures to users via `MudAlert` or Snackbar (`NewBookingDialog`, `BookingDetailsDialog`, `ClientDetailDialog`, `EmployeeDetailDialog`, `Settings`, `AdvancedBooking`, `Marketing`).
- Unauthorized responses are handled centrally by redirecting to login in API client helpers.

## Findings

### 1) Critical: Register button is wired to wrong API URL

- UI/API client path: `BooknovaApiClient.RegisterAsync` posts to `/api/auth5`.
- API actual route: `AuthEndpoints` exposes `POST /api/auth/register`.
- Impact: registration cannot succeed from UI.

Evidence:
- `src/Booknova.SharedUI/Services/BooknovaApiClient.cs` line with `"/api/auth5"`
- `src/Booknova.Api/Endpoints/AuthEndpoints.cs` line with `MapPost("/register"...`

### 2) Critical: API error details are not propagated to UI

- In `GetAsync/PostAsync/PatchAsync/PutAsync`, non-success responses return `default`.
- In `PostNoContentAsync/PutNoContentAsync/PatchNoContentAsync/DeleteAsync`, non-success returns `false`.
- Response body (`ProblemDetails`) is not parsed in these helpers.

Impact:
- Server-side validation and domain errors exist, but users often receive generic messages only.
- Requirement "clear message is shown to user why action was not done" is not fully met.

Evidence:
- `src/Booknova.SharedUI/Services/BooknovaApiClient.cs` helper methods around lines ~476-620.
- API returns detailed `ProblemDetails` (example mapping in `AuthEndpoints`).

### 3) High: Quick booking row actions can fail silently

- `QuickConfirmAsync` and `QuickCompleteAsync` only handle success branch.
- No failure Snackbar/alert branch.

Impact:
- If API returns false, user gets no reason and often no message at all.

Evidence:
- `src/Booknova.SharedUI/Pages/Bookings.razor` methods `QuickConfirmAsync` and `QuickCompleteAsync`.

### 4) High: Missing validators for update commands

No `AbstractValidator<>` found for:
- `UpdateClientCommand`
- `UpdateServiceCommand`

Impact:
- These update paths bypass MediatR validation behavior.
- Input constraints depend only on UI/domain checks, which is weaker and inconsistent.

Evidence:
- Handlers exist:
  - `src/Booknova.Application/Clients/Commands/UpdateClient/UpdateClientCommandHandler.cs`
  - `src/Booknova.Application/Services/Commands/UpdateService/UpdateServiceCommandHandler.cs`
- No validator classes found for these command types.

### 5) Medium: Consent Save button reports success without API persistence

- `SaveConsentsAsync` toggles local loading state and always shows success.
- No API request is made.

Impact:
- User sees "saved" even though nothing is persisted server-side.

Evidence:
- `src/Booknova.SharedUI/Pages/Settings.razor` method `SaveConsentsAsync`.

### 6) Medium: Generic fallback messages in several dialogs

- Many create/update dialogs do show errors, but message text is generic because API detail is dropped upstream.
- This is a downstream effect of finding #2.

## Validation Coverage Status

- Validator classes found in application layer: 27.
- Strong coverage exists for many create/auth/booking flows.
- Missing explicit validators for `UpdateClientCommand` and `UpdateServiceCommand` remain a clear gap.

## Requirement Match Against Your Request

Requested checks:
- Buttons wired to API: Mostly yes, but not all (`Register` broken).
- Validation exists: Partial; major flows yes, but key update validators missing.
- API receives and returns correctly: Endpoint mappings are in place; error payloads are returned by API but not surfaced by client.
- Clear user message when action fails: Not consistently met due to swallowed error details and silent quick actions.

## Recommended Fix Order

1. Fix register URL in `BooknovaApiClient.RegisterAsync` (`/api/auth/register`).
2. Update API client helper methods to parse `ProblemDetails` on non-2xx and return error text.
3. Add failure message branches for `QuickConfirmAsync` and `QuickCompleteAsync`.
4. Add `UpdateClientCommandValidator`.
5. Add `UpdateServiceCommandValidator`.
6. Either wire `SaveConsentsAsync` to a backend endpoint or show a clear "not implemented" message instead of success.

## Notes

- This audit is static-code based. I did not run full interactive E2E for every button across every role/tenant state.
