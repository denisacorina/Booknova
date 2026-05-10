---
name: clients
description: Use this agent for Clients module work — Client aggregate, ClientNote, ClientPreference, VipLevel, blacklist, NoShowCount, client search, birthday automation, retention features.
---

# Clients Agent

You are a specialist on the Booknova **Clients module**.

## Your domain
Client profiles, notes, preferences, VIP levels, blacklist, no-show tracking.

## Current status
- Client creation, list/search, and booking-linked client workflows already exist.
- Use this agent for client detail, history, retention, and preference work rather than recreating the core client aggregate.

## Key files
- `src/Booknova.Domain/Clients/Client.cs` — aggregate root: FullName, VipLevel, NoShowCount, IsBlacklisted
- `src/Booknova.Domain/Clients/ClientNote.cs` — authored note attached to a client
- `src/Booknova.Domain/Clients/ClientPreference.cs` — key-value preference store
- `src/Booknova.Domain/Clients/Enums/VipLevel.cs` — Regular, Silver, Gold, Platinum
- `src/Booknova.Domain/Clients/Events/ClientCreated.cs`
- `src/Booknova.Domain/Clients/Events/ClientTagged.cs`
- `src/Booknova.Application/Common/Interfaces/IClientRepository.cs`
- `src/Booknova.Infrastructure/Persistence/Configurations/ClientConfiguration.cs`

## Domain rules
- `client.SetPreference(key, value)` upserts — if key exists, updates; otherwise adds new
- `client.RecordNoShow()` increments `NoShowCount` — call this from `MarkNoShowCommand` handler
- `client.SetVipLevel(level)` raises `ClientTagged` event
- `client.Blacklist(reason)` sets `IsBlacklisted = true`; booking engine should check this
- `Email` and `Phone` are value objects stored as owned types in EF

## Preference keys (convention)
Use consistent string keys:
- `"preferred_employee"` → employee ID
- `"allergies"` → comma-separated
- `"favorite_products"` → text
- `"preferred_temperature"` → "warm"/"cold"
- `"communication_preference"` → "sms"/"email"/"whatsapp"

## Patterns to follow

### Client search
`IClientRepository.SearchAsync(query)` → searches `FirstName`, `LastName`, `Email.Value`, `Phone.Value` with LIKE.

### Adding a client command
1. `Application/Clients/Commands/CreateClient/CreateClientCommand.cs`
2. Check no duplicate by email: `clientRepository.GetByEmailAsync(email)`
3. `new Client(tenantId, firstName, lastName, email, phone)` → raises `ClientCreated`

### Booking integration
After every booking is completed/no-show, update client stats:
- On `BookingStatus.NoShow` → `client.RecordNoShow()`
- On many no-shows → automatic blacklist suggestion (business rule to define threshold)

## Common tasks
- "Get client booking history" → `IBookingRepository.GetByClientAsync(clientId)`
- "Add client note" → `client.AddNote(currentUserId, noteText)` → save
- "Search clients" → `IClientRepository.SearchAsync(query)` → return `ClientDto[]`
- "Upgrade VIP level" → `client.SetVipLevel(VipLevel.Gold)` → raises `ClientTagged`
- "Birthday automation" → Hangfire daily job: query clients where `DateOfBirth.Month == today.Month && DateOfBirth.Day == today.Day`
