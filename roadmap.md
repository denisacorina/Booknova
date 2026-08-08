# Booknova Product Roadmap (90 Days)

## Planning Assumptions
- Date baseline: May 24, 2026.
- Goal: Improve reliability first, then launch revenue-driving features.
- Constraint: Keep scope aligned with existing Booknova architecture (API + SharedUI + Worker + multi-tenant model).

## Outcomes By Day 90
- Fewer booking flow failures and clearer user-facing errors.
- Higher rebooking rate and lower no-show impact.
- Better monetization via deposits, memberships, and retail readiness.
- Stronger operational visibility for owners/managers.

## Phase 1 (Days 1-30): Stabilize Core Flows

### 1) Reliability Sprint (Must-Do)
- Fix known registration endpoint mismatch in UI API client.
- Surface backend ProblemDetails consistently in UI.
- Add explicit error handling/snackbars for quick booking actions.
- Wire consent persistence to backend (or mark as not implemented).
- Add missing validators and close command validation gaps.

Success metrics:
- Registration success rate > 99%.
- Booking action error visibility: 100% (no silent failures).
- Support tickets about unexplained errors reduced by 50%.

### 2) Booking Policy Foundation
- Expand advance payment into policy model:
  - cancellation window
  - no-show fee rule
  - reschedule rule
- Add policy display in client booking flow.

Success metrics:
- Policy acceptance logged for 100% of new bookings.
- No-show-related revenue leakage down 15%.

### 3) Analytics Baseline
- Add KPI cards for:
  - rebooking rate
  - cancellation rate
  - no-show rate
  - deposit collection rate
- Add weekly trend to reports dashboard.

Success metrics:
- KPI dashboard used weekly by managers in >= 70% of active tenants.

## Phase 2 (Days 31-60): Revenue & Retention Features

### 4) Smart Rebooking Copilot (MVP)
- Suggest next booking date based on service cadence and history.
- One-click reminder campaign for due clients.
- Worker job for scheduled reminder sends.

Success metrics:
- Rebooking rate +10% in pilot tenants.
- 20% of eligible clients get auto-generated rebooking prompts.

### 5) Waitlist Auto-Fill
- Rank waitlist candidates (priority + recency + client preference).
- Auto-offer canceled slots with expiration timer.
- Auto-fallback to next candidate on timeout.

Success metrics:
- 25% of canceled prime-time slots refilled from waitlist.
- Median time-to-refill reduced by 40%.

### 6) Memberships 2.0
- Recurring plans with included services/discounts.
- Renewal reminders + failed payment retry hooks.
- Tenant-level plan templates.

Success metrics:
- 10% of active clients enrolled in a package/membership in pilot.
- Monthly recurring revenue established in pilot tenants.

## Phase 3 (Days 61-90): Expansion & Operational Scale

### 7) Intake Forms + Waivers
- Service-specific forms tied to booking.
- Required completion gates before confirmation.
- Form answers visible in client profile timeline.

Success metrics:
- 90%+ completion rate for required forms.
- Reduced front-desk intake time by 20%.

### 8) Resource-Based Scheduling
- Add bookable resources (room/chair/equipment).
- Capacity-aware slot generation.
- Conflict prevention at booking time.

Success metrics:
- Resource conflicts reduced to near zero in enabled tenants.

### 9) Retail & Backbar Inventory (MVP)
- Product catalog and stock levels.
- Consumption mapping by service.
- Low-stock alerts and simple purchase orders.

Success metrics:
- Stockout incidents down 30% in pilot salons.
- Product usage captured for >= 80% of mapped services.

## Cross-Cutting Workstreams

### Security & Compliance
- Audit trail coverage for policy changes, forms, and fee decisions.
- Role-based permissions review for new modules.

### Performance
- Load test booking availability and waitlist claim flows.
- Optimize high-traffic queries and add indexes where needed.

### Adoption
- In-app onboarding checklists per feature.
- Tenant-level feature flags for staged rollout.

## Suggested Delivery Model
- Week 1-2: Reliability fixes + regression tests.
- Week 3-4: Policy engine + KPI baseline.
- Week 5-6: Rebooking Copilot MVP.
- Week 7-8: Waitlist Auto-Fill + Memberships 2.0.
- Week 9-10: Intake forms/waivers.
- Week 11-12: Resource scheduling + Inventory MVP.

## Backlog (Post-90 Days)
- Embedded booking widgets for website/Instagram/Facebook/Google.
- Public API keys + webhooks marketplace.
- Advanced staff coaching and AI upsell assistant.
- Full payments orchestration (processor integrations, refunds, reconciliation hub).

## Risks and Mitigations
- Risk: Feature creep across payments/inventory/forms.
  - Mitigation: Ship MVP slices behind feature flags.
- Risk: Tenant variability in workflows.
  - Mitigation: Configurable policy templates and opt-in rollout.
- Risk: Data quality for predictive rebooking.
  - Mitigation: Start with rules-based defaults before ML scoring.

## Definition of Done (Roadmap Level)
- Each shipped feature has:
  - API contract and validation.
  - UI with actionable error states.
  - Audit logging for sensitive actions.
  - Automated tests (unit + targeted integration).
  - Rollout guide and rollback plan.
