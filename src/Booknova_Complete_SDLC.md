# Booknova — Complete SDLC Documentation

# 1. Product Overview

Booknova is a modern multi-tenant SaaS ecosystem for:
- beauty salons
- barbershops
- nail studios
- wellness centers
- spas
- aesthetic clinics
- freelancers
- multi-location chains

The platform combines:
- booking
- salon management
- marketplace discovery
- white-label infrastructure
- business operations
- analytics
- customer engagement

into a unified platform.

---

# 2. Product Vision

Booknova aims to become the modern operating system for service-based beauty and wellness businesses across Europe.

The platform should:
- simplify operations
- reduce no-shows
- improve customer retention
- provide premium booking experiences
- support marketplace discovery
- provide white-label digital infrastructure

---

# 3. Product Goals

## Business Goals
- Rapid salon onboarding
- Subscription growth
- Marketplace expansion
- White-label monetization
- International scaling

## Technical Goals
- Modular scalable architecture
- Realtime synchronization
- High performance calendar
- Secure tenant isolation
- Mobile-first UX

---

# 4. SDLC Methodology

## Methodology
Agile Scrum + Continuous Delivery

## Sprint Duration
2 weeks

## Release Strategy
- MVP
- Closed Beta
- Public Launch
- Country Expansion
- Enterprise Expansion

---

# 5. Recommended Architecture

## Architecture Style
Modular Monolith + Clean Architecture + DDD

## Why Modular Monolith
- Faster development
- Easier debugging
- Lower infrastructure complexity
- Easier transactions
- Better for MVP and scaling phase

---

# 6. Technical Stack

## Backend
- ASP.NET Core
- Entity Framework Core
- PostgreSQL
- Redis
- SignalR
- Hangfire / Worker Services

## Frontend
- Blazor Web App

## Mobile
- .NET MAUI

## Infrastructure
- Azure
- Docker
- GitHub Actions
- Cloudflare

## Payments
- Stripe

## Notifications
- Firebase
- Twilio
- Email provider

---

# 7. Infrastructure Architecture

Clients
→ Cloudflare
→ Load Balancer
→ Multiple API Instances
→ PostgreSQL
→ Redis
→ Blob Storage
→ Worker Services

---

# 8. Database Strategy

## Database Design
Shared Database + TenantId

## Important Principles
- Main DB = source of truth
- Redis for cache and locks
- Workers for async processing
- Staging tables for imports

---

# 9. Main Modules

- Identity
- Tenants
- Salons
- Employees
- Services
- Booking
- Calendar
- Clients
- Notifications
- Payments
- Marketplace
- WhiteLabel
- Subscriptions
- Analytics
- DataMigration
- Loyalty
- Marketing
- Reviews
- Reports
- AuditLogs
- Settings

---

# 10. Main Functionalities

# 10.1 Client Functionalities

## Authentication
- Register
- Login
- Social login
- Password reset
- 2FA
- Session management

## Profile
- Edit profile
- Upload avatar
- Save preferences
- Save payment methods
- View booking history

## Discovery
- Search salons
- Search employees
- Search services
- Nearby salons
- Trending salons
- Featured salons

## Filters
- Price
- Rating
- Availability
- Distance
- Gender preference
- Languages spoken
- Service categories

## Booking
- Instant booking
- Select employee
- Select service
- Multi-service booking
- Group booking
- Add notes
- Reschedule
- Cancel
- Rebook

## Payments
- Deposit payments
- Full payments
- Tips
- Gift cards
- Promo codes
- Split payments

## Reviews
- Leave reviews
- Upload photos
- Rate employee
- Edit own reviews

## Favorites
- Favorite salons
- Favorite employees
- Favorite services

## Notifications
- Push notifications
- Email reminders
- SMS reminders

---

# 10.2 Salon Functionalities

## Salon Management
- Create salon profile
- Multiple locations
- Working hours
- Social links
- Galleries
- Service categories

## Employee Management
- Add employees
- Edit employees
- Employee schedules
- Breaks
- Holidays
- Commission settings
- Role permissions

## Service Management
- Add services
- Duration
- Price
- Dynamic pricing
- Buffer times
- Service packages
- Membership services

## Calendar
- Day view
- Week view
- Month view
- Drag-and-drop
- Color coding
- Multi-employee calendar
- Blocked slots
- Temporary holds

## Client Management
- Client history
- Notes
- VIP tags
- Blacklist
- No-show tracking
- Retention tracking

## Reports
- Revenue
- Bookings
- Employee performance
- Retention
- Occupancy
- Cancellation rate

## Notifications
- Booking reminders
- Cancellation alerts
- Staff notifications
- Payment notifications

## Payments
- Subscription management
- Refunds
- Deposits
- Invoices

---

# 10.3 Marketplace Functionalities

- Search
- Reviews
- Ratings
- Availability search
- Last-minute slots
- Promotions
- Featured businesses
- Popular services
- Personalized discovery

---

# 10.4 White-Label Functionalities

- Custom logo
- Custom colors
- Custom domain
- Custom homepage
- Hide Booknova branding
- Branded booking pages
- Marketplace synchronization
- Shared backend synchronization

---

# 10.5 Admin Functionalities

- Tenant management
- Subscription management
- Marketplace moderation
- Review moderation
- Country management
- Currency management
- Tax management
- Audit logs
- Analytics dashboard

---

# 11. Advanced Features (Differentiators)

# Features NOT common in Mero/Fresha/etc

## 1. Smart Waitlist
If someone cancels:
- automatically notify waiting clients
- first accepted user gets slot

---

## 2. Dynamic Pricing
Salon can:
- increase price during peak hours
- reduce price for empty slots
- apply seasonal pricing

---

## 3. Shared Family Accounts
Clients can:
- book for family members
- manage children appointments
- manage couple bookings

---

## 4. Loyalty Wallet
Clients collect:
- cashback
- points
- rewards
- referrals

---

## 5. Marketplace + WhiteLabel Sync
Salon can:
- receive marketplace bookings
- receive white-label bookings
- manage everything in one dashboard

---

## 6. Last Minute Marketplace
Special marketplace:
- discounted last-minute slots
- empty slot recovery

---

## 7. Smart Rebooking
Automatic suggestions:
- “Your next haircut is recommended in 4 weeks”

---

## 8. Queue / Walk-In Mode
Useful for:
- barbershops
- quick services

Clients can:
- join queue remotely
- track waiting time live

---

## 9. Group Booking
- bridal packages
- couples
- multiple services together

---

## 10. Client Preferences
Store:
- preferred employee
- allergies
- favorite products
- preferred temperature/music/drinks

---

## 11. Salon Internal Chat
Realtime communication between:
- receptionist
- employees
- managers

---

## 12. Advanced Employee Permissions
Granular access control:
- reports
- pricing
- calendar
- clients
- analytics

---

## 13. WhiteLabel Mobile Apps
Enterprise salons can have:
- branded apps
- synced backend

---

## 14. QR Check-In
Clients scan QR:
- arrival confirmation
- automatic check-in

---

## 15. Client Retention Automation
Automatic:
- birthday offers
- inactivity reminders
- review requests

---

## 16. Smart Multi-Location Routing
Clients automatically suggested:
- nearest location
- best availability

---

## 17. Hybrid Booking Modes
Salon can enable:
- instant booking
- approval-required booking

---

## 18. Marketplace Ranking System
Ranking based on:
- ratings
- cancellations
- no-shows
- response time
- retention

---

# 12. Functional Requirements

# Authentication

FR-001 User registration
FR-002 Secure login
FR-003 Password reset
FR-004 2FA support
FR-005 Role-based permissions

# Multi-Tenant

FR-006 Tenant isolation
FR-007 Multiple salons per user
FR-008 Independent tenant settings

# Booking

FR-009 Availability validation
FR-010 Double booking prevention
FR-011 Temporary slot hold
FR-012 Booking confirmation
FR-013 Cancellation support
FR-014 Rescheduling support
FR-015 Group bookings
FR-016 Recurring bookings

# Calendar

FR-017 Drag-and-drop appointments
FR-018 Employee schedules
FR-019 Blocked slots
FR-020 Holiday management
FR-021 Realtime synchronization

# Payments

FR-022 Deposit payments
FR-023 Full payments
FR-024 Refund support
FR-025 Tips support
FR-026 Promo codes
FR-027 Subscription billing

# Notifications

FR-028 SMS reminders
FR-029 Push notifications
FR-030 Email reminders
FR-031 Retry failed notifications

# Reviews

FR-032 Verified reviews
FR-033 Employee ratings
FR-034 Review moderation

# WhiteLabel

FR-035 Custom branding
FR-036 Custom domains
FR-037 Marketplace sync

# Data Migration

FR-038 CSV import
FR-039 Excel import
FR-040 Import validation
FR-041 Import rollback

---

# 13. Non-Functional Requirements

# Performance

NFR-001 Booking response < 3 seconds
NFR-002 Calendar response < 500ms
NFR-003 Fast search response
NFR-004 Realtime updates under 1 second

# Scalability

NFR-005 Horizontal scaling
NFR-006 Multi-country support
NFR-007 Multi-language support
NFR-008 Multi-currency support

# Security

NFR-009 Tenant isolation
NFR-010 Encrypted communication
NFR-011 Secure password hashing
NFR-012 Audit logging
NFR-013 Role validation
NFR-014 Payment provider compliance

# Reliability

NFR-015 99.5% uptime
NFR-016 Retry failed jobs
NFR-017 Transaction-safe booking
NFR-018 Queue resilience

# Maintainability

NFR-019 Modular architecture
NFR-020 Automated tests
NFR-021 API documentation
NFR-022 Loose coupling

# Usability

NFR-023 Mobile-first UI
NFR-024 Accessible UI
NFR-025 Fast onboarding
NFR-026 Minimal booking steps

# Compliance

NFR-027 GDPR support
NFR-028 Data export
NFR-029 Data deletion
NFR-030 Consent management

---

# 14. Edge Cases

# Booking Edge Cases

- Simultaneous bookings
- Employee unavailable after selection
- Appointment overlap
- Booking during blocked hours
- Timezone conflicts
- Expired temporary hold
- Service duration changes

# Payment Edge Cases

- Webhook delays
- Duplicate webhook
- Failed refunds
- Currency mismatch
- Chargebacks

# Notification Edge Cases

- SMS provider downtime
- Delayed notifications
- Duplicate reminders

# Import Edge Cases

- Invalid CSV structure
- Duplicate clients
- Missing employee references
- Partial import failures

# WhiteLabel Edge Cases

- Invalid DNS configuration
- Expired subscription
- Wrong tenant routing

---

# 15. Worker Architecture

## API Responsibilities
- Authentication
- Booking
- Dashboard
- Marketplace
- White-label APIs

## Worker Responsibilities
- Email jobs
- SMS jobs
- Push notifications
- Payment webhooks
- Import jobs
- Cleanup jobs

## Scheduler Responsibilities
- Reminders
- Subscription checks
- Daily reports
- Cleanup tasks

---

# 16. Testing Strategy

## Unit Tests
- Booking logic
- Availability
- Payment rules

## Integration Tests
- Booking flow
- Payment flow
- Notification flow

## UI Tests
- Mobile booking flow
- Calendar UX
- Dashboard UX

## Security Tests
- Tenant isolation
- Role permissions
- Webhook validation

---

# 17. Deployment Strategy

## CI/CD
GitHub Actions + Docker

## Deployment Flow
1. Build
2. Tests
3. Deploy staging
4. QA validation
5. Production deployment

---

# 18. Pricing Strategy

## Free
- 1 employee
- Basic booking

## Starter
- Notifications
- Marketplace listing

## Pro
- Deposits
- Reports
- Advanced calendar

## WhiteLabel
- Custom branding
- Custom domains
- White-label booking pages

---

# 19. Branding Direction

## Style
Modern Premium SaaS

## Colors
- Deep Indigo (#1E1B4B)
- Soft Violet (#7C3AED)
- Soft Peach (#F59E8B)

## Typography
- Plus Jakarta Sans
- Inter

---

# 20. Final Positioning

Booknova should be positioned as:

"The modern operating system for beauty and wellness businesses."
