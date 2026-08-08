# Buttons Audit - All Pages

Date: 2026-05-24
Scope: all Razor pages/components in:
- `src/Booknova.SharedUI`
- `src/Booknova.Mobile`
- `src/Booknova.Web`

## Scan Coverage

- Total `.razor` files scanned: 75
- Files with explicit click/submit handlers (`@onclick` / `OnClick` / `OnValidSubmit` / `OnSubmit`): 49
- Total handler references found: 367

## Result

Most buttons are wired and trigger either API calls or intended local UI behavior.  
However, there are important failures that violate the requirement "clear message is shown when action is not done".

## Critical Findings

### 1) Register action is wired to wrong API route

- Client call: `POST /api/auth5`
- Actual endpoint: `POST /api/auth/register`

Files:
- `src/Booknova.SharedUI/Services/BooknovaApiClient.cs` (RegisterAsync)
- `src/Booknova.Api/Endpoints/AuthEndpoints.cs` (`MapPost("/register", ...)`)

Impact:
- Register button cannot complete successfully.

### 2) API error details are swallowed globally

In `BooknovaApiClient` helper methods (`GetAsync`, `PostAsync`, `PatchAsync`, `PutAsync`, `PostNoContentAsync`, `PutNoContentAsync`, `PatchNoContentAsync`, `DeleteAsync`), non-success responses return `default`/`false` without parsing response `ProblemDetails`.

File:
- `src/Booknova.SharedUI/Services/BooknovaApiClient.cs`

Impact:
- Many buttons show generic failure text instead of the real backend reason.

## High Findings

### 3) Silent-failure status buttons on Bookings page

`QuickConfirmAsync` and `QuickCompleteAsync` only show success messages; failure path has no user message.

File:
- `src/Booknova.SharedUI/Pages/Bookings.razor`

### 4) Silent-failure status buttons on Employee Portal page

`ConfirmBookingAsync`, `CompleteBookingAsync`, and `DeclineBookingAsync` only show success messages; failure path has no user message.

File:
- `src/Booknova.SharedUI/Pages/EmployeePortal.razor`

### 5) Missing validators for update commands

No validator classes found for:
- `UpdateClientCommand`
- `UpdateServiceCommand`

Files:
- `src/Booknova.Application/Clients/Commands/UpdateClient/UpdateClientCommandHandler.cs`
- `src/Booknova.Application/Services/Commands/UpdateService/UpdateServiceCommandHandler.cs`

Impact:
- Update-button requests for these flows are less protected by server-side validation than other modules.

## Medium Findings

### 6) Consent "Save" button is not connected to API

`SaveConsentsAsync` only updates local state and always shows success.

File:
- `src/Booknova.SharedUI/Pages/Settings.razor`

Impact:
- User sees "saved" while data is not persisted server-side.

## What Is Already Good

- The majority of button-triggered operations across Bookings, Calendar, Clients, Employees, Services, Marketing, Academy, Loyalty, Packages, WhiteLabel, and Client Portal do call `BooknovaApiClient` methods.
- Most dialogs/pages include visible error surfaces (`MudAlert`/Snackbar).
- Unauthorized API responses are centrally handled (redirect to login).

## Verdict Against Your Requirement

- "All buttons wired correctly to API": **No** (register route is broken; consent save not wired).
- "Validation exists": **Partial** (strong overall, but missing for UpdateClient/UpdateService).
- "API receives correctly": **Mostly yes**, but some routes/actions are wrong or stubbed.
- "Clear reason shown when action fails": **Not consistently** (global error-detail swallowing + silent failure buttons).

## Priority Fix Order

1. Fix `RegisterAsync` URL to `/api/auth/register`.
2. Update API client helpers to parse and return `ProblemDetails.Detail` on non-2xx.
3. Add failure messages for booking quick actions in `Bookings.razor` and `EmployeePortal.razor`.
4. Add `UpdateClientCommandValidator` and `UpdateServiceCommandValidator`.
5. Wire consent save to backend or show explicit "not implemented".
