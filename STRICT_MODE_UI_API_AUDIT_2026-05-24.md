# Strict Mode UI/API Validation Audit (Refreshed)
Date: 2026-05-24
Scope: Full app strict-mode pass + GUID exposure pass in client-facing UI/navigation.

## Status
- Core UI actions: wired to API and now return clear user-facing success/error/warning messages in the touched pages/components from prior pass.
- Generic non-API-load catch messaging: replaced in key dashboard/list/load flows previously identified.
- GUID exposure in visible UI text: removed in known pages (ImportMigration, Loyalty, Reviews, ClientReviews, ClientSalonDetails, AuditLogs).
- GUID exposure in client-portal links/URLs: removed from active generated links.

## New Fixes Applied In This Refresh
1. Clean client URLs (no GUID query/path in active generated links)
- `ClientSalons`: booking links now use `?salon=<slug>`.
- `ClientDashboard`: view/book links now use slug-only routes; draft resume now uses slug URL; rebook fallback now opens clean `/client-portal/book`.
- `MapWithPreview`: salon/book links now use slug-only URLs.
- `ClientSalonDetails`: canonical route now slug-first and generated book links use `?salon=<slug>`.`r`n- `ClientProfile`: favourite salon links now use slug-only detail URLs.

2. Booking page slug resolution
- `ClientBook` now accepts `?salon=<slug>` and resolves the salon internally without exposing GUIDs in URL.

## Backward Compatibility
- Legacy route `@page "/client-portal/salon/{Slug}/{SalonId:guid}"` remains supported for old deep links, but all currently generated links are slug-only.

## Verification
- Build: `dotnet build src/Booknova.SharedUI/Booknova.SharedUI.csproj -v minimal`
- Result: Success (0 errors, 4 pre-existing warnings in `AdvancedBooking.razor` unused fields).

## Remaining Risks / Follow-up
- Old bookmarked links with GUIDs may still be used by users; app continues to support them intentionally.
- If required, next pass can fully deprecate GUID route support and auto-redirect all old GUID links to slug-only canonical URLs everywhere.

