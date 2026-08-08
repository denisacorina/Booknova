using Booknova.Domain.Bookings;
using Booknova.Domain.Bookings.ValueObjects;
using Booknova.Domain.Clients;
using Booknova.Domain.Clients.Enums;
using Booknova.Domain.Employees;
using Booknova.Domain.Employees.ValueObjects;
using Booknova.Domain.Identity;
using Booknova.Domain.Salons;
using Booknova.Domain.Salons.ValueObjects;
using Booknova.Domain.Services;
using Booknova.Domain.Services.ValueObjects;
using Booknova.Domain.Shared.ValueObjects;
using Booknova.Domain.Tenants;
using Booknova.Domain.AdvancedBooking;
using Booknova.Domain.Calendar;
using Booknova.Domain.Loyalty;
using Booknova.Domain.Marketplace;
using Booknova.Domain.WhiteLabel;
using Booknova.Domain.Admin;
using Booknova.Domain.Reviews;
using Microsoft.AspNetCore.Identity;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Hosting;
using Microsoft.Extensions.Logging;

namespace Booknova.Infrastructure.Persistence;

public static class DbSeeder
{
    public static async Task SeedAsync(IServiceProvider services)
    {
        using var scope = services.CreateScope();
        var sp = scope.ServiceProvider;
        var logger = sp.GetRequiredService<ILogger<AppDbContext>>();

        try
        {
            var db = sp.GetRequiredService<AppDbContext>();
            try
            {
                await db.Database.MigrateAsync();
            }
            catch (InvalidOperationException ex) when (ex.Message?.Contains("PendingModelChangesWarning") == true)
            {
                // Development convenience: allow startup even if migrations are pending.
                // This avoids crashing the app during iterative model changes. Consider
                // running `dotnet ef migrations add` and `dotnet ef database update`
                // to permanently persist the schema changes.
                logger.LogWarning(ex, "Pending model changes detected; skipping automatic migration.");
            }

            await SeedRolesAsync(sp, logger);
            await SeedDevelopmentUsersAsync(sp, logger);
        }
        catch (Exception ex)
        {
            logger.LogError(ex, "An error occurred while seeding the database");
            throw;
        }
    }

    private static async Task SeedRolesAsync(IServiceProvider sp, ILogger logger)
    {
        var roleManager = sp.GetRequiredService<RoleManager<AppRole>>();

        string[] roles =
        [
            AppRole.Names.SuperAdmin,
            AppRole.Names.TenantAdmin,
            AppRole.Names.SalonManager,
            AppRole.Names.Employee,
            AppRole.Names.Receptionist,
            AppRole.Names.Client,
        ];

        foreach (var roleName in roles)
        {
            if (!await roleManager.RoleExistsAsync(roleName))
            {
                var role = new AppRole(roleName)
                {
                    Description = roleName switch
                    {
                        AppRole.Names.SuperAdmin    => "Platform administrator with full access",
                        AppRole.Names.TenantAdmin   => "Owner/admin of a salon tenant",
                        AppRole.Names.SalonManager  => "Manager of a specific salon location",
                        AppRole.Names.Employee      => "Staff member (stylist, therapist, etc.)",
                        AppRole.Names.Receptionist  => "Front desk / booking management",
                        AppRole.Names.Client        => "End-customer accessing the client portal",
                        _                           => null,
                    }
                };
                await roleManager.CreateAsync(role);
                logger.LogInformation("Created role: {Role}", roleName);
            }
        }
    }

    private static async Task SeedDevelopmentUsersAsync(IServiceProvider sp, ILogger logger)
    {
        var environment = sp.GetService<IHostEnvironment>();
        if (environment?.IsDevelopment() != true)
            return;

        var userManager = sp.GetRequiredService<UserManager<AppUser>>();
        var db          = sp.GetRequiredService<AppDbContext>();

        // Ensure the demo tenant exists
        var tenant = await db.Tenants
            .IgnoreQueryFilters()
            .FirstOrDefaultAsync(t => t.Slug == "booknova-demo-studio");
        Salon? salon = null;

        if (tenant is null)
        {
            tenant = new Tenant("Booknova Demo Studio", "booknova-demo-studio");
            await db.Tenants.AddAsync(tenant);

            salon = new Salon(tenant.Id, "Booknova Demo Studio");
            salon.AddLocation("Main location", new Address("1 Demo Street", "Chisinau", "Moldova"));
            await db.Salons.AddAsync(salon);
            await db.SaveChangesAsync();
        }
        else
        {
            salon = await db.Salons
                .IgnoreQueryFilters()
                .Include(s => s.Locations)
                .FirstOrDefaultAsync(s => s.TenantId == tenant.Id);
        }

        if (salon is null) return;

        // Seed one user per role
        await EnsureUserAsync(userManager, tenant.Id,
            "Demo", "Owner", "owner@booknova.dev", "Booknova123!", AppRole.Names.TenantAdmin, logger);

        await EnsureUserAsync(userManager, tenant.Id,
            "Sara", "Manager", "manager@booknova.dev", "Booknova123!", AppRole.Names.SalonManager, logger);

        await EnsureUserAsync(userManager, tenant.Id,
            "Alex", "Stylist", "employee@booknova.dev", "Booknova123!", AppRole.Names.Employee, logger);

        await EnsureUserAsync(userManager, tenant.Id,
            "Rina", "Desk", "receptionist@booknova.dev", "Booknova123!", AppRole.Names.Receptionist, logger);

        await EnsureUserAsync(userManager, null,
            "Super", "Admin", "superadmin@booknova.dev", "Booknova123!", AppRole.Names.SuperAdmin, logger);

        await EnsureUserAsync(userManager, tenant.Id,
            "Demo", "Client", "client@booknova.dev", "Booknova123!", AppRole.Names.Client, logger);

        await EnsureUserAsync(userManager, tenant.Id,
            "Mia", "Client", "client2@booknova.dev", "Booknova123!", AppRole.Names.Client, logger);
        await EnsureUserAsync(userManager, tenant.Id,
            "Noah", "Frontdesk", "reception2@booknova.dev", "Booknova123!", AppRole.Names.Receptionist, logger);
        await EnsureUserAsync(userManager, tenant.Id,
            "Luca", "Stylist", "employee2@booknova.dev", "Booknova123!", AppRole.Names.Employee, logger);
        await EnsureUserAsync(userManager, tenant.Id,
            "Eva", "Manager", "manager2@booknova.dev", "Booknova123!", AppRole.Names.SalonManager, logger);
        await EnsureAdditionalDiscoverySalonsAsync(db, tenant.Id, logger);
        await SeedDemoDataAsync(db, tenant.Id, salon, logger);
        await EnsureDemoClientProfileAsync(db, tenant.Id, logger);
        await EnsureEmployeeUserLinksAsync(db, userManager, tenant.Id, salon.Id, logger);
        await SeedFeatureDataAsync(db, tenant.Id, salon, logger);

        logger.LogInformation("Demo credentials - owner: owner@booknova.dev | manager: manager@booknova.dev / manager2@booknova.dev | employee: employee@booknova.dev / employee2@booknova.dev | receptionist: receptionist@booknova.dev / reception2@booknova.dev | client: client@booknova.dev / client2@booknova.dev | password: Booknova123!");
    }

    private static async Task EnsureUserAsync(
        UserManager<AppUser> userManager,
        Guid? tenantId,
        string firstName, string lastName,
        string email, string password,
        string role,
        ILogger logger)
    {
        var user = await userManager.FindByEmailAsync(email);
        if (user is not null)
        {
            if (!await userManager.IsInRoleAsync(user, role))
                await userManager.AddToRoleAsync(user, role);
            return;
        }

        user = new AppUser(firstName, lastName, email);
        if (tenantId.HasValue) user.AssignTenant(tenantId.Value);

        var result = await userManager.CreateAsync(user, password);
        if (!result.Succeeded)
        {
            logger.LogWarning("Could not create user {Email}: {Errors}",
                email, string.Join(", ", result.Errors.Select(e => e.Description)));
            return;
        }

        await userManager.AddToRoleAsync(user, role);
        logger.LogInformation("Created {Role} user: {Email}", role, email);
    }

    private static async Task EnsureDemoClientProfileAsync(AppDbContext db, Guid tenantId, ILogger logger)
    {
        var exists = await db.Set<Client>()
            .IgnoreQueryFilters()
            .AnyAsync(c => c.TenantId == tenantId && c.Email != null && c.Email.Value == "client@booknova.dev");

        if (exists)
            return;

        var client = new Client(
            tenantId,
            "Demo",
            "Client",
            new Email("client@booknova.dev"),
            new PhoneNumber("+37369100000"));

        await db.Set<Client>().AddAsync(client);
        await db.SaveChangesAsync();

        logger.LogInformation("Created demo client profile: client@booknova.dev");
    }

    private static async Task EnsureEmployeeUserLinksAsync(
        AppDbContext db,
        UserManager<AppUser> userManager,
        Guid tenantId,
        Guid salonId,
        ILogger logger)
    {
        var primaryUser = await userManager.FindByEmailAsync("employee@booknova.dev");
        var secondaryUser = await userManager.FindByEmailAsync("employee2@booknova.dev");
        if (primaryUser is null && secondaryUser is null)
            return;

        var employees = await db.Set<Employee>()
            .IgnoreQueryFilters()
            .Where(e => e.TenantId == tenantId && e.SalonId == salonId)
            .ToListAsync();

        if (employees.Count == 0)
            return;

        var changed = false;

        if (primaryUser is not null)
        {
            var primaryEmployee = employees.FirstOrDefault(e =>
                string.Equals(e.FirstName, "Marco", StringComparison.OrdinalIgnoreCase) &&
                string.Equals(e.LastName, "Russo", StringComparison.OrdinalIgnoreCase))
                ?? employees.FirstOrDefault(e => e.UserId == null)
                ?? employees.First();

            if (primaryEmployee.UserId != primaryUser.Id)
            {
                primaryEmployee.LinkUser(primaryUser.Id);
                changed = true;
                logger.LogInformation("Linked {Email} to employee {Employee}",
                    "employee@booknova.dev", primaryEmployee.FullName);
            }
        }

        if (secondaryUser is not null)
        {
            var secondaryEmployee = employees.FirstOrDefault(e =>
                string.Equals(e.FirstName, "Astrid", StringComparison.OrdinalIgnoreCase) &&
                string.Equals(e.LastName, "Lindqvist", StringComparison.OrdinalIgnoreCase))
                ?? employees.FirstOrDefault(e => e.UserId == null)
                ?? employees.FirstOrDefault(e => e.UserId != secondaryUser.Id);

            if (secondaryEmployee is not null && secondaryEmployee.UserId != secondaryUser.Id)
            {
                secondaryEmployee.LinkUser(secondaryUser.Id);
                changed = true;
                logger.LogInformation("Linked {Email} to employee {Employee}",
                    "employee2@booknova.dev", secondaryEmployee.FullName);
            }
        }

        if (changed)
            await db.SaveChangesAsync();
    }

    private static async Task EnsureAdditionalDiscoverySalonsAsync(AppDbContext db, Guid tenantId, ILogger logger)
    {
        var existing = await db.Set<Salon>()
            .IgnoreQueryFilters()
            .Where(s => s.TenantId == tenantId)
            .ToListAsync();

        if (existing.Count >= 4)
            return;

        var clients = await db.Set<Client>().IgnoreQueryFilters().Where(c => c.TenantId == tenantId).Take(6).ToListAsync();

        var templates = new[]
        {
            new
            {
                Name = "North Glow Studio",
                City = "Chisinau",
                Country = "Moldova",
                Logo = "https://images.unsplash.com/photo-1487412947147-5cebf100ffc2?auto=format&fit=crop&w=1200&q=80",
                Services = new (string Category, string Name, decimal Price, int Duration)[]
                {
                    ("Hair", "Precision Haircut", 60m, 50),
                    ("Hair", "Color Refresh", 95m, 80),
                    ("Skin", "Hydrating Facial", 70m, 60),
                }
            },
            new
            {
                Name = "Riverfront Beauty Loft",
                City = "Balti",
                Country = "Moldova",
                Logo = "https://images.unsplash.com/photo-1522337360788-8b13dee7a37e?auto=format&fit=crop&w=1200&q=80",
                Services = new (string Category, string Name, decimal Price, int Duration)[]
                {
                    ("Nails", "Gel Manicure", 42m, 55),
                    ("Nails", "Spa Pedicure", 48m, 65),
                    ("Hair", "Blowout", 45m, 40),
                }
            },
            new
            {
                Name = "Old Town Barber Atelier",
                City = "Chisinau",
                Country = "Moldova",
                Logo = "https://images.unsplash.com/photo-1622287162716-f311baa1a2b8?auto=format&fit=crop&w=1200&q=80",
                Services = new (string Category, string Name, decimal Price, int Duration)[]
                {
                    ("Beard", "Beard Sculpt", 30m, 40),
                    ("Beard", "Classic Shave", 28m, 35),
                    ("Hair", "Men's Cut", 38m, 45),
                }
            }
        };

        foreach (var t in templates)
        {
            if (existing.Any(s => s.Name == t.Name))
                continue;

            var salon = new Salon(tenantId, t.Name);
            salon.AddLocation("Main location", new Address("1 Central Street", t.City, t.Country));
            salon.SetContact(null, null, t.Logo);
            await db.Set<Salon>().AddAsync(salon);
            await db.SaveChangesAsync();

            var categories = new Dictionary<string, ServiceCategory>(StringComparer.OrdinalIgnoreCase);
            foreach (var item in t.Services)
            {
                if (!categories.TryGetValue(item.Category, out var cat))
                {
                    cat = new ServiceCategory(tenantId, salon.Id, item.Category, "#374151");
                    categories[item.Category] = cat;
                    await db.Set<ServiceCategory>().AddAsync(cat);
                }
            }
            await db.SaveChangesAsync();

            Employee? employee = null;
            var salonServices = new List<Service>();
            foreach (var item in t.Services)
            {
                if (employee is null)
                {
                    employee = new Employee(tenantId, salon.Id, "Demo", "Specialist");
                    employee.SetCommission(new Commission(0));
                    // Add Mon-Sat 09:00-19:00 schedule
                    var wDays = new[] { DayOfWeek.Monday, DayOfWeek.Tuesday, DayOfWeek.Wednesday,
                                        DayOfWeek.Thursday, DayOfWeek.Friday, DayOfWeek.Saturday };
                    var locId = salon.Locations.Count > 0 ? salon.Locations[0].Id : Guid.Empty;
                    foreach (var wd in wDays)
                        employee.SetSchedule(locId, wd, new TimeOnly(9, 0), new TimeOnly(19, 0));
                }
                var service = new Service(tenantId, salon.Id, categories[item.Category].Id, item.Name, new Money(item.Price, "EUR"), new Duration(item.Duration));
                service.Update(item.Name, null, new Duration(item.Duration), new Duration(0));
                salonServices.Add(service);
                await db.Set<Service>().AddAsync(service);
            }
            if (employee is not null)
                await db.Set<Employee>().AddAsync(employee);

            await db.SaveChangesAsync();

            // Link employee to all salon services via EmployeeServiceOffer
            if (employee is not null)
            {
                foreach (var svc in salonServices)
                    await db.Set<EmployeeServiceOffer>().AddAsync(
                        new EmployeeServiceOffer(tenantId, salon.Id, employee.Id, svc.Id, svc.Price.Amount, svc.Duration.Minutes));
                await db.SaveChangesAsync();
            }

            if (employee is not null && clients.Count > 0)
            {
                var firstService = await db.Set<Service>().IgnoreQueryFilters().Where(x => x.SalonId == salon.Id).FirstAsync();
                for (var i = 0; i < Math.Min(3, clients.Count); i++)
                {
                    var review = new Domain.Reviews.Review(
                        tenantId,
                        Guid.NewGuid(),
                        salon.Id,
                        employee.Id,
                        clients[i].Id,
                        4 + (i % 2),
                        i % 2 == 0 ? "Great service and clean place." : "Friendly team and good results.",
                        true);
                    await db.Set<Domain.Reviews.Review>().AddAsync(review);
                }
            }

            await db.SaveChangesAsync();
            logger.LogInformation("Seeded additional discovery salon {Salon}", t.Name);
        }
    }

    // ─────────────────────────────────────────────────────────────
    // Demo data: employees, categories, services, clients, bookings
    // ─────────────────────────────────────────────────────────────
    private static async Task SeedDemoDataAsync(AppDbContext db, Guid tenantId, Salon salon, ILogger logger)
    {
        var hasEmployees = await db.Set<Employee>()
            .IgnoreQueryFilters()
            .AnyAsync(e => e.TenantId == tenantId);
        var hasClients = await db.Set<Client>()
            .IgnoreQueryFilters()
            .AnyAsync(c => c.TenantId == tenantId);
        var hasServices = await db.Set<Service>()
            .IgnoreQueryFilters()
            .AnyAsync(s => s.TenantId == tenantId);
        var hasBookings = await db.Set<Booking>()
            .IgnoreQueryFilters()
            .AnyAsync(b => b.TenantId == tenantId);

        if (hasEmployees && hasClients && hasServices && hasBookings)
        {
            // Patch: add schedules to existing employees if none exist
            var hasSchedules = await db.Set<EmployeeSchedule>()
                .IgnoreQueryFilters()
                .AnyAsync(s => s.TenantId == tenantId);

            if (!hasSchedules)
            {
                var existingEmployees = await db.Set<Employee>()
                    .IgnoreQueryFilters()
                    .Where(e => e.TenantId == tenantId)
                    .ToListAsync();

                var existingLocationId = salon.Locations.Count > 0 ? salon.Locations[0].Id : Guid.Empty;
                var patchStart = new TimeOnly(9, 0);
                var patchEnd   = new TimeOnly(19, 0);
                var patchDays  = new[] { DayOfWeek.Monday, DayOfWeek.Tuesday, DayOfWeek.Wednesday,
                                         DayOfWeek.Thursday, DayOfWeek.Friday, DayOfWeek.Saturday };
                foreach (var emp in existingEmployees)
                    foreach (var day in patchDays)
                        emp.SetSchedule(existingLocationId, day, patchStart, patchEnd);

                await db.SaveChangesAsync();
                logger.LogInformation("Patched schedules for {Count} existing employees", existingEmployees.Count);
            }

            // Patch: add schedules to discovery salon employees that have none
            var discoverySalons = await db.Set<Salon>()
                .IgnoreQueryFilters()
                .Include(s => s.Locations)
                .Where(s => s.TenantId == tenantId && s.Id != salon.Id)
                .ToListAsync();
            foreach (var ds in discoverySalons)
            {
                var dsEmployees = await db.Set<Employee>()
                    .IgnoreQueryFilters()
                    .Where(e => e.TenantId == tenantId && e.SalonId == ds.Id)
                    .ToListAsync();
                var dsLocId = ds.Locations.Count > 0 ? ds.Locations[0].Id : Guid.Empty;
                var patchDays2 = new[] { DayOfWeek.Monday, DayOfWeek.Tuesday, DayOfWeek.Wednesday,
                                         DayOfWeek.Thursday, DayOfWeek.Friday, DayOfWeek.Saturday };
                foreach (var dse in dsEmployees)
                {
                    // Remove any bad schedules with Guid.Empty locationId then re-patch
                    if (!dse.Schedules.Any() || dse.Schedules.Any(s => s.LocationId == Guid.Empty))
                    {
                        await db.Set<EmployeeSchedule>()
                            .IgnoreQueryFilters()
                            .Where(s => s.EmployeeId == dse.Id)
                            .ExecuteDeleteAsync();
                        foreach (var wd in patchDays2)
                            dse.SetSchedule(dsLocId, wd, new TimeOnly(9, 0), new TimeOnly(19, 0));
                    }

                    // Patch: add missing offers for this employee's salon services
                    var hasOffers = await db.Set<EmployeeServiceOffer>()
                        .IgnoreQueryFilters()
                        .AnyAsync(o => o.TenantId == tenantId && o.SalonId == ds.Id && o.EmployeeId == dse.Id);
                    if (!hasOffers)
                    {
                        var dsSvcs = await db.Set<Service>().IgnoreQueryFilters()
                            .Where(s => s.TenantId == tenantId && s.SalonId == ds.Id && s.IsActive)
                            .ToListAsync();
                        foreach (var dsSvc in dsSvcs)
                            await db.Set<EmployeeServiceOffer>().AddAsync(
                                new EmployeeServiceOffer(tenantId, ds.Id, dse.Id, dsSvc.Id, dsSvc.Price.Amount, dsSvc.Duration.Minutes));
                    }
                }
            }
            await db.SaveChangesAsync();
            return;
        }

        if (hasEmployees || hasClients || hasServices || hasBookings)
        {
            logger.LogInformation("Resetting partial demo data for tenant {TenantId}", tenantId);

            await db.Set<Booking>().IgnoreQueryFilters().Where(b => b.TenantId == tenantId).ExecuteDeleteAsync();
            await db.Set<Service>().IgnoreQueryFilters().Where(s => s.TenantId == tenantId).ExecuteDeleteAsync();
            await db.Set<ServiceCategory>().IgnoreQueryFilters().Where(c => c.TenantId == tenantId).ExecuteDeleteAsync();
            await db.Set<Client>().IgnoreQueryFilters().Where(c => c.TenantId == tenantId).ExecuteDeleteAsync();
            await db.Set<Employee>().IgnoreQueryFilters().Where(e => e.TenantId == tenantId).ExecuteDeleteAsync();
        }

        logger.LogInformation("Seeding demo data for tenant {TenantId}", tenantId);

        var locationId = salon.Locations.Count > 0 ? salon.Locations[0].Id : Guid.Empty;

        // ── Employees ────────────────────────────────────────────
        var lea    = new Employee(tenantId, salon.Id, "Léa",    "Moreau");
        var yusuf  = new Employee(tenantId, salon.Id, "Yusuf",  "Demir");
        var astrid = new Employee(tenantId, salon.Id, "Astrid", "Lindqvist");
        var marco  = new Employee(tenantId, salon.Id, "Marco",  "Russo");

        lea.Update("Léa",    "Moreau",    null, null, "Hair");
        yusuf.Update("Yusuf",  "Demir",    null, null, "Beard");
        astrid.Update("Astrid", "Lindqvist", null, null, "Hair & Nails");
        marco.Update("Marco",  "Russo",    null, null, "Spa & Massage");

        lea.SetCommission(new Commission(15));
        yusuf.SetCommission(new Commission(10));
        astrid.SetCommission(new Commission(20));
        marco.SetCommission(new Commission(12));

        // ── Employee schedules (Mon–Sat 09:00–19:00) ────────────
        var workStart = new TimeOnly(9, 0);
        var workEnd   = new TimeOnly(19, 0);
        var workDays  = new[] { DayOfWeek.Monday, DayOfWeek.Tuesday, DayOfWeek.Wednesday,
                                DayOfWeek.Thursday, DayOfWeek.Friday, DayOfWeek.Saturday };
        foreach (var emp in new[] { lea, yusuf, astrid, marco })
            foreach (var day in workDays)
                emp.SetSchedule(locationId, day, workStart, workEnd);

        var employees = new[] { lea, yusuf, astrid, marco };
        await db.Set<Employee>().AddRangeAsync(employees);

        // ── Service categories ───────────────────────────────────
        var catHair  = new ServiceCategory(tenantId, salon.Id, "Hair",    "#1E1B4B");
        var catNails = new ServiceCategory(tenantId, salon.Id, "Nails",   "#F59E8B");
        var catBeard = new ServiceCategory(tenantId, salon.Id, "Beard",   "#7C3AED");
        var catSkin  = new ServiceCategory(tenantId, salon.Id, "Skin",    "#059669");
        var catSpa   = new ServiceCategory(tenantId, salon.Id, "Spa",     "#0891B2");
        await db.Set<ServiceCategory>().AddRangeAsync(catHair, catNails, catBeard, catSkin, catSpa);
        await db.SaveChangesAsync();

        // ── Services ─────────────────────────────────────────────
        var svcCut        = new Service(tenantId, salon.Id, catHair.Id,  "Cut & blow dry",     new Money(55,  "EUR"), new Duration(45));
        var svcBalayage   = new Service(tenantId, salon.Id, catHair.Id,  "Balayage + gloss",   new Money(110, "EUR"), new Duration(90));
        var svcColor      = new Service(tenantId, salon.Id, catHair.Id,  "Color correction",   new Money(150, "EUR"), new Duration(120));
        var svcHighlights = new Service(tenantId, salon.Id, catHair.Id,  "Highlights",         new Money(85,  "EUR"), new Duration(75));
        var svcWedding    = new Service(tenantId, salon.Id, catHair.Id,  "Wedding hair",       new Money(180, "EUR"), new Duration(120));
        var svcManicure   = new Service(tenantId, salon.Id, catNails.Id, "Manicure",           new Money(35,  "EUR"), new Duration(45));
        var svcPedicure   = new Service(tenantId, salon.Id, catNails.Id, "Pedicure",           new Money(45,  "EUR"), new Duration(60));
        var svcBeard      = new Service(tenantId, salon.Id, catBeard.Id, "Beard trim & shave", new Money(30,  "EUR"), new Duration(45));
        var svcHotTowel   = new Service(tenantId, salon.Id, catBeard.Id, "Hot towel shave",    new Money(28,  "EUR"), new Duration(30));
        var svcFacial     = new Service(tenantId, salon.Id, catSkin.Id,  "Classic facial",     new Money(65,  "EUR"), new Duration(60));
        var svcMassage    = new Service(tenantId, salon.Id, catSpa.Id,   "Relaxing massage",   new Money(80,  "EUR"), new Duration(60));

        var services = new[]
        {
            svcCut, svcBalayage, svcColor, svcHighlights, svcWedding,
            svcManicure, svcPedicure, svcBeard, svcHotTowel, svcFacial, svcMassage,
        };
        foreach (var service in services)
            service.Update(service.Name, service.Description, service.Duration, new Duration(0));
        await db.Set<Service>().AddRangeAsync(services);

        // ── Clients ──────────────────────────────────────────────
        var marta    = new Client(tenantId, "Marta",    "Kowalski",   new Email("marta.k@example.com"),      new PhoneNumber("+37369100001"));
        var sofia    = new Client(tenantId, "Sofia",    "Romano",     new Email("sofia@example.it"),          new PhoneNumber("+37369100002"));
        var yusufC   = new Client(tenantId, "Yusuf",    "Demir",      new Email("yd@example.com"),            null);
        var astridC  = new Client(tenantId, "Astrid",   "Lindqvist",  new Email("astrid@example.se"),         new PhoneNumber("+37369100003"));
        var mira     = new Client(tenantId, "Mira",     "Patel",      new Email("mira.p@example.com"),        new PhoneNumber("+37369100004"));
        var tomas    = new Client(tenantId, "Tomas",    "Berg",       new Email("tomas@example.no"),          null);
        var camille  = new Client(tenantId, "Camille",  "Boucher",    new Email("cb@example.fr"),             new PhoneNumber("+37369100005"));
        var erik     = new Client(tenantId, "Erik",     "Voss",       new Email("erik@example.de"),           null);
        var lisa     = new Client(tenantId, "Lisa",     "Petrova",    new Email("lisa.p@example.com"),        new PhoneNumber("+37369100006"));
        var greta    = new Client(tenantId, "Greta",    "Hansen",     new Email("greta@example.dk"),          new PhoneNumber("+37369100007"));
        var diana    = new Client(tenantId, "Diana",    "Florescu",   new Email("diana.f@example.com"),       new PhoneNumber("+37369100008"));
        var ioana    = new Client(tenantId, "Ioana",    "Popescu",    new Email("ioana.p@example.com"),       new PhoneNumber("+37369100009"));
        var andrei   = new Client(tenantId, "Andrei",   "Ionescu",    new Email("andrei.i@example.com"),      null);
        var elena    = new Client(tenantId, "Elena",    "Munteanu",   new Email("elena.m@example.com"),       new PhoneNumber("+37369100010"));
        var radu     = new Client(tenantId, "Radu",     "Constantin", new Email("radu.c@example.com"),        null);
        var ana      = new Client(tenantId, "Ana",      "Georgescu",  new Email("ana.g@example.com"),         new PhoneNumber("+37369100011"));
        var victor   = new Client(tenantId, "Victor",   "Stanescu",   new Email("victor.s@example.com"),     null);
        var carmen   = new Client(tenantId, "Carmen",   "Dumitrescu", new Email("carmen.d@example.com"),     new PhoneNumber("+37369100012"));
        var bogdan   = new Client(tenantId, "Bogdan",   "Popa",       new Email("bogdan.p@example.com"),     null);
        var nicoleta = new Client(tenantId, "Nicoleta", "Dinu",       new Email("nicoleta.d@example.com"),   new PhoneNumber("+37369100013"));
        var mihai    = new Client(tenantId, "Mihai",    "Radulescu",  new Email("mihai.r@example.com"),      null);
        var adriana  = new Client(tenantId, "Adriana",  "Nastase",    new Email("adriana.n@example.com"),    new PhoneNumber("+37369100014"));
        var cristian = new Client(tenantId, "Cristian", "Barbu",      new Email("cristian.b@example.com"),   null);
        var laura    = new Client(tenantId, "Laura",    "Enache",     new Email("laura.e@example.com"),      new PhoneNumber("+37369100015"));
        var daniel   = new Client(tenantId, "Daniel",   "Moldovan",   new Email("daniel.m@example.com"),     null);
        var roxana   = new Client(tenantId, "Roxana",   "Preda",      new Email("roxana.p@example.com"),     new PhoneNumber("+37369100016"));
        var cosmin   = new Client(tenantId, "Cosmin",   "Rus",        new Email("cosmin.r@example.com"),     null);
        var oana     = new Client(tenantId, "Oana",     "Vlad",       new Email("oana.v@example.com"),       new PhoneNumber("+37369100017"));
        var florin   = new Client(tenantId, "Florin",   "Anghel",     new Email("florin.a@example.com"),     null);
        var raluca   = new Client(tenantId, "Raluca",   "Serban",     new Email("raluca.s@example.com"),     new PhoneNumber("+37369100018"));

        // VIP levels
        marta.SetVipLevel(VipLevel.Gold);
        mira.SetVipLevel(VipLevel.Platinum);
        greta.SetVipLevel(VipLevel.Gold);
        sofia.SetVipLevel(VipLevel.Silver);
        camille.SetVipLevel(VipLevel.Silver);
        diana.SetVipLevel(VipLevel.Platinum);
        ioana.SetVipLevel(VipLevel.Gold);
        elena.SetVipLevel(VipLevel.Silver);
        carmen.SetVipLevel(VipLevel.Gold);
        nicoleta.SetVipLevel(VipLevel.Silver);
        laura.SetVipLevel(VipLevel.Gold);

        // No-shows
        yusufC.RecordNoShow();
        erik.RecordNoShow();
        andrei.RecordNoShow();
        radu.RecordNoShow();
        radu.RecordNoShow();
        bogdan.RecordNoShow();

        var clientList = new[]
        {
            marta, sofia, yusufC, astridC, mira, tomas, camille, erik, lisa, greta,
            diana, ioana, andrei, elena, radu, ana, victor, carmen, bogdan, nicoleta,
            mihai, adriana, cristian, laura, daniel, roxana, cosmin, oana, florin, raluca
        };
        await db.Set<Client>().AddRangeAsync(clientList);
        await db.SaveChangesAsync();

        // ── Bookings ─────────────────────────────────────────────
        var today = DateTime.UtcNow.Date;
        var bookings = new List<Booking>();

        // Today's bookings
        bookings.Add(MakeBooking(tenantId, salon.Id, locationId, lea.Id,    marta.Id,    today.AddHours(9),  45,  svcCut.Id,        55,  "EUR", BookingState.Confirmed));
        bookings.Add(MakeBooking(tenantId, salon.Id, locationId, yusuf.Id,  tomas.Id,    today.AddHours(10), 45,  svcBeard.Id,      30,  "EUR", BookingState.Confirmed));
        bookings.Add(MakeBooking(tenantId, salon.Id, locationId, astrid.Id, sofia.Id,    today.AddHours(11), 90,  svcBalayage.Id,   110, "EUR", BookingState.Confirmed));
        bookings.Add(MakeBooking(tenantId, salon.Id, locationId, marco.Id,  erik.Id,     today.AddHours(9),  60,  svcMassage.Id,    80,  "EUR", BookingState.Completed));
        bookings.Add(MakeBooking(tenantId, salon.Id, locationId, lea.Id,    mira.Id,     today.AddHours(14), 120, svcColor.Id,      150, "EUR", BookingState.Pending));
        bookings.Add(MakeBooking(tenantId, salon.Id, locationId, yusuf.Id,  camille.Id,  today.AddHours(15), 45,  svcManicure.Id,   35,  "EUR", BookingState.Pending));
        bookings.Add(MakeBooking(tenantId, salon.Id, locationId, astrid.Id, diana.Id,    today.AddHours(13), 60,  svcFacial.Id,     65,  "EUR", BookingState.Confirmed));
        bookings.Add(MakeBooking(tenantId, salon.Id, locationId, marco.Id,  ioana.Id,    today.AddHours(16), 60,  svcMassage.Id,    80,  "EUR", BookingState.Pending));

        // Tomorrow
        var tomorrow = today.AddDays(1);
        bookings.Add(MakeBooking(tenantId, salon.Id, locationId, lea.Id,    greta.Id,    tomorrow.AddHours(9),  75,  svcHighlights.Id, 85,  "EUR", BookingState.Confirmed));
        bookings.Add(MakeBooking(tenantId, salon.Id, locationId, astrid.Id, marta.Id,    tomorrow.AddHours(11), 60,  svcFacial.Id,     65,  "EUR", BookingState.Confirmed));
        bookings.Add(MakeBooking(tenantId, salon.Id, locationId, marco.Id,  lisa.Id,     tomorrow.AddHours(14), 60,  svcMassage.Id,    80,  "EUR", BookingState.Pending));
        bookings.Add(MakeBooking(tenantId, salon.Id, locationId, yusuf.Id,  astridC.Id,  tomorrow.AddHours(10), 30,  svcHotTowel.Id,   28,  "EUR", BookingState.Confirmed));
        bookings.Add(MakeBooking(tenantId, salon.Id, locationId, lea.Id,    elena.Id,    tomorrow.AddHours(15), 45,  svcCut.Id,        55,  "EUR", BookingState.Pending));
        bookings.Add(MakeBooking(tenantId, salon.Id, locationId, astrid.Id, ana.Id,      tomorrow.AddHours(13), 45,  svcManicure.Id,   35,  "EUR", BookingState.Confirmed));

        // Day after tomorrow
        var dayAfter = today.AddDays(2);
        bookings.Add(MakeBooking(tenantId, salon.Id, locationId, lea.Id,    sofia.Id,    dayAfter.AddHours(10), 120, svcColor.Id,      150, "EUR", BookingState.Confirmed));
        bookings.Add(MakeBooking(tenantId, salon.Id, locationId, astrid.Id, mira.Id,     dayAfter.AddHours(14), 90,  svcBalayage.Id,   110, "EUR", BookingState.Pending));
        bookings.Add(MakeBooking(tenantId, salon.Id, locationId, marco.Id,  tomas.Id,    dayAfter.AddHours(9),  60,  svcMassage.Id,    80,  "EUR", BookingState.Confirmed));
        bookings.Add(MakeBooking(tenantId, salon.Id, locationId, yusuf.Id,  carmen.Id,   dayAfter.AddHours(11), 45,  svcBeard.Id,      30,  "EUR", BookingState.Confirmed));
        bookings.Add(MakeBooking(tenantId, salon.Id, locationId, lea.Id,    nicoleta.Id, dayAfter.AddHours(13), 75,  svcHighlights.Id, 85,  "EUR", BookingState.Pending));

        // Next week
        var nextWeek = today.AddDays(7);
        bookings.Add(MakeBooking(tenantId, salon.Id, locationId, lea.Id,    greta.Id,    nextWeek.AddHours(9),  120, svcWedding.Id,    180, "EUR", BookingState.Confirmed));
        bookings.Add(MakeBooking(tenantId, salon.Id, locationId, astrid.Id, mira.Id,     nextWeek.AddHours(14), 60,  svcFacial.Id,     65,  "EUR", BookingState.Confirmed));
        bookings.Add(MakeBooking(tenantId, salon.Id, locationId, yusuf.Id,  tomas.Id,    nextWeek.AddHours(10), 60,  svcMassage.Id,    80,  "EUR", BookingState.Pending));
        bookings.Add(MakeBooking(tenantId, salon.Id, locationId, marco.Id,  diana.Id,    nextWeek.AddHours(11), 90,  svcBalayage.Id,   110, "EUR", BookingState.Confirmed));
        bookings.Add(MakeBooking(tenantId, salon.Id, locationId, lea.Id,    laura.Id,    nextWeek.AddHours(15), 45,  svcCut.Id,        55,  "EUR", BookingState.Pending));

        // Past 30 days — rich history for reports
        var allClients = clientList.ToArray();
        var allServices = new (Guid Id, int Dur, decimal Price)[]
        {
            (svcCut.Id, 45, 55), (svcBalayage.Id, 90, 110), (svcColor.Id, 120, 150),
            (svcHighlights.Id, 75, 85), (svcManicure.Id, 45, 35), (svcPedicure.Id, 60, 45),
            (svcBeard.Id, 45, 30), (svcFacial.Id, 60, 65), (svcMassage.Id, 60, 80),
        };
        var allEmployees = employees;
        var rng = new Random(42);

        for (var dayOffset = 1; dayOffset <= 30; dayOffset++)
        {
            var day = today.AddDays(-dayOffset);
            var count = 3 + rng.Next(5); // 3–7 bookings per past day
            for (var i = 0; i < count; i++)
            {
                var emp  = allEmployees[rng.Next(allEmployees.Length)];
                var cli  = allClients[rng.Next(allClients.Length)];
                var svc  = allServices[rng.Next(allServices.Length)];
                var hour = 9 + rng.Next(8);
                var state = rng.Next(10) switch
                {
                    < 6 => BookingState.Completed,
                    < 7 => BookingState.Cancelled,
                    < 8 => BookingState.NoShow,
                    _   => BookingState.Completed
                };
                bookings.Add(MakeBooking(tenantId, salon.Id, locationId,
                    emp.Id, cli.Id, day.AddHours(hour), svc.Dur, svc.Id, svc.Price, "EUR", state,
                    state == BookingState.Cancelled ? "Client request" : null));
            }
        }

        await db.Set<Booking>().AddRangeAsync(bookings);
        await db.SaveChangesAsync();

        logger.LogInformation(
            "Seeded {Employees} employees, {Services} services, {Clients} clients, {Bookings} bookings",
            employees.Length, services.Length, clientList.Length, bookings.Count);
    }

    private enum BookingState { Pending, Confirmed, Completed, Cancelled, NoShow }

    private static Booking MakeBooking(
        Guid tenantId, Guid salonId, Guid locationId,
        Guid employeeId, Guid clientId,
        DateTime start, int durationMinutes,
        Guid serviceId, decimal price, string currency,
        BookingState state,
        string? cancelReason = null)
    {
        var end = start.AddMinutes(durationMinutes);
        var timeSlot = new TimeSlot(start, end);
        var money    = new Money(price, currency);

        var booking = new Booking(tenantId, salonId, locationId, employeeId, clientId, timeSlot, money);
        booking.AddSlot(serviceId, employeeId, new TimeSlot(start, end), new Money(price, currency));

        switch (state)
        {
            case BookingState.Confirmed:
                booking.Confirm();
                break;
            case BookingState.Completed:
                booking.Confirm();
                booking.Complete();
                break;
            case BookingState.Cancelled:
                booking.Cancel(cancelReason ?? "Cancelled");
                break;
            case BookingState.NoShow:
                booking.Confirm();
                booking.MarkNoShow();
                break;
        }

        return booking;
    }

    private static async Task SeedFeatureDataAsync(AppDbContext db, Guid tenantId, Salon salon, ILogger logger)
    {
        var clients = await db.Set<Client>().IgnoreQueryFilters().Where(c => c.TenantId == tenantId).OrderBy(c => c.CreatedAt).Take(12).ToListAsync();
        var employees = await db.Set<Employee>().IgnoreQueryFilters().Where(e => e.TenantId == tenantId && e.SalonId == salon.Id).Take(4).ToListAsync();
        var services = await db.Set<Service>().IgnoreQueryFilters().Where(s => s.TenantId == tenantId && s.IsActive).Take(8).ToListAsync();
        var bookings = await db.Set<Booking>().IgnoreQueryFilters().Where(b => b.TenantId == tenantId).OrderByDescending(b => b.CreatedAt).Take(40).ToListAsync();
        var locationId = salon.Locations.FirstOrDefault()?.Id;

        if (clients.Count == 0 || employees.Count == 0 || services.Count == 0 || locationId is null)
            return;

        if (!await db.Set<FamilyMember>().IgnoreQueryFilters().AnyAsync(x => x.TenantId == tenantId))
        {
            await db.Set<FamilyMember>().AddRangeAsync(
                new FamilyMember(tenantId, clients[0].Id, "Emma", "Daughter"),
                new FamilyMember(tenantId, clients[0].Id, "Mihai", "Spouse"),
                new FamilyMember(tenantId, clients[1].Id, "Ana", "Mother"));
        }

        if (!await db.Set<WaitlistEntry>().IgnoreQueryFilters().AnyAsync(x => x.TenantId == tenantId))
        {
            var d1 = DateOnly.FromDateTime(DateTime.UtcNow.AddDays(1));
            var d2 = DateOnly.FromDateTime(DateTime.UtcNow.AddDays(2));
            await db.Set<WaitlistEntry>().AddRangeAsync(
                new WaitlistEntry(tenantId, salon.Id, employees[0].Id, services[0].Id, clients[2].Id, d1),
                new WaitlistEntry(tenantId, salon.Id, employees[1].Id, services[1].Id, clients[3].Id, d1),
                new WaitlistEntry(tenantId, salon.Id, null, services[2].Id, clients[4].Id, d2));
        }

        if (!await db.Set<QueueEntry>().IgnoreQueryFilters().AnyAsync(x => x.TenantId == tenantId))
        {
            await db.Set<QueueEntry>().AddRangeAsync(
                new QueueEntry(tenantId, salon.Id, clients[5].Id, services[0].Id, 1),
                new QueueEntry(tenantId, salon.Id, clients[6].Id, services[1].Id, 2),
                new QueueEntry(tenantId, salon.Id, clients[7].Id, null, 3));
        }

        if (!await db.Set<RecurringBookingTemplate>().IgnoreQueryFilters().AnyAsync(x => x.TenantId == tenantId))
        {
            await db.Set<RecurringBookingTemplate>().AddRangeAsync(
                new RecurringBookingTemplate(tenantId, salon.Id, employees[0].Id, clients[0].Id, services[0].Id, DayOfWeek.Monday, new TimeOnly(10, 0), 45, 8),
                new RecurringBookingTemplate(tenantId, salon.Id, employees[1].Id, clients[1].Id, services[1].Id, DayOfWeek.Thursday, new TimeOnly(15, 0), 60, 6));
        }

        if (!await db.Set<BlockedSlot>().IgnoreQueryFilters().AnyAsync(x => x.TenantId == tenantId))
        {
            var tomorrow = DateTime.UtcNow.Date.AddDays(1);
            await db.Set<BlockedSlot>().AddRangeAsync(
                new BlockedSlot(tenantId, salon.Id, employees[0].Id, new TimeSlot(tomorrow.AddHours(12), tomorrow.AddHours(13)), "Lunch break"),
                new BlockedSlot(tenantId, salon.Id, null, new TimeSlot(tomorrow.AddHours(18), tomorrow.AddHours(19)), "Deep cleaning"));
        }

        if (!await db.Set<LoyaltyWallet>().IgnoreQueryFilters().AnyAsync(x => x.TenantId == tenantId))
        {
            var w1 = new LoyaltyWallet(tenantId, clients[0].Id, "MARTA100");
            var w2 = new LoyaltyWallet(tenantId, clients[1].Id, "SOFIA200");
            var w3 = new LoyaltyWallet(tenantId, clients[2].Id, "YUSUF300");
            w1.AddPoints(480);
            w2.AddPoints(220);
            w3.AddPoints(120);
            await db.Set<LoyaltyWallet>().AddRangeAsync(w1, w2, w3);
        }

        if (!await db.Set<ReferralRecord>().IgnoreQueryFilters().AnyAsync(x => x.TenantId == tenantId))
        {
            await db.Set<ReferralRecord>().AddRangeAsync(
                new ReferralRecord(tenantId, clients[0].Id, clients[3].Id, 50),
                new ReferralRecord(tenantId, clients[1].Id, clients[4].Id, 30));
        }

        if (!await db.Set<WhiteLabelSetting>().IgnoreQueryFilters().AnyAsync(x => x.TenantId == tenantId))
        {
            var wl = new WhiteLabelSetting(tenantId);
            wl.Update(
                "https://picsum.photos/seed/booknova-white/200/120",
                "#1E1B4B",
                "#F59E8B",
                "demo.booknova.local",
                false,
                true,
                "US",
                "USD",
                "en");
            await db.Set<WhiteLabelSetting>().AddAsync(wl);
        }

        if (!await db.Set<EmployeeServiceOffer>().IgnoreQueryFilters().AnyAsync(x => x.TenantId == tenantId && x.SalonId == salon.Id))
        {
            var allSvc = await db.Set<Service>().IgnoreQueryFilters()
                .Where(s => s.TenantId == tenantId && s.IsActive && s.SalonId == salon.Id)
                .ToListAsync();
            var byName = allSvc.ToDictionary(s => s.Name, StringComparer.OrdinalIgnoreCase);

            var leaServices   = new[] { "Cut & blow dry", "Balayage + gloss", "Color correction", "Highlights", "Wedding hair" };
            var yusufServices = new[] { "Beard trim & shave", "Hot towel shave", "Cut & blow dry" };
            var astridServices = new[] { "Manicure", "Pedicure", "Classic facial", "Cut & blow dry" };
            var marcoServices  = new[] { "Relaxing massage", "Classic facial" };

            var empOfferMap = new[] { (employees[0], leaServices), (employees[1], yusufServices),
                                       (employees[2], astridServices), (employees[3], marcoServices) };

            var offerEntities = new List<EmployeeServiceOffer>();
            foreach (var (emp, svcNames) in empOfferMap)
                foreach (var name in svcNames)
                    if (byName.TryGetValue(name, out var svc))
                        offerEntities.Add(new EmployeeServiceOffer(tenantId, salon.Id, emp.Id, svc.Id, svc.Price.Amount, svc.Duration.Minutes));

            await db.Set<EmployeeServiceOffer>().AddRangeAsync(offerEntities);
            await db.SaveChangesAsync();
        }

        if (!await db.Set<MarketplacePromotion>().IgnoreQueryFilters().AnyAsync(x => x.TenantId == tenantId))
        {
            var now = DateTime.UtcNow;
            await db.Set<MarketplacePromotion>().AddRangeAsync(
                new MarketplacePromotion(tenantId, salon.Id, services[0].Id, "Morning glow -20%", 20, now.AddDays(-2), now.AddDays(10)),
                new MarketplacePromotion(tenantId, salon.Id, services[1].Id, "Weekend refresh -15%", 15, now.AddDays(-1), now.AddDays(14)));
        }

        if (!await db.Set<EmployeeServicePromotion>().IgnoreQueryFilters().AnyAsync(x => x.TenantId == tenantId))
        {
            var now = DateTime.UtcNow;
            await db.Set<EmployeeServicePromotion>().AddRangeAsync(
                new EmployeeServicePromotion(tenantId, employees[0].Id, services[0].Id, "Lea haircut happy hour -25%", 25, now.AddDays(-1), now.AddDays(10)),
                new EmployeeServicePromotion(tenantId, employees[1].Id, services[1].Id, "Yusuf beard week -15%", 15, now.AddDays(-2), now.AddDays(7)),
                new EmployeeServicePromotion(tenantId, employees[2].Id, services[2].Id, "Astrid skin boost -20%", 20, now.AddDays(-3), now.AddDays(12)));
        }

        if (!await db.Set<Review>().IgnoreQueryFilters().AnyAsync(x => x.TenantId == tenantId))
        {
            var doneBookings = bookings.Where(b => b.Status == Booknova.Domain.Bookings.Enums.BookingStatus.Completed).Take(8).ToList();
            foreach (var b in doneBookings)
            {
                var rev = new Review(tenantId, b.Id, b.SalonId, b.EmployeeId, b.ClientId, 4 + (doneBookings.IndexOf(b) % 2), "Great experience, punctual and friendly staff.", true);
                await db.Set<Review>().AddAsync(rev);
            }
        }

        if (!await db.Set<TenantModeration>().IgnoreQueryFilters().AnyAsync(x => x.TenantId == tenantId))
            await db.Set<TenantModeration>().AddAsync(new TenantModeration(tenantId, false, null));

        if (!await db.Set<CountryTaxSetting>().IgnoreQueryFilters().AnyAsync())
        {
            await db.Set<CountryTaxSetting>().AddRangeAsync(
                new CountryTaxSetting("MD", "Moldova", "EUR", 20m, true),
                new CountryTaxSetting("RO", "Romania", "RON", 19m, true),
                new CountryTaxSetting("US", "United States", "USD", 8.5m, true));
        }

        await db.SaveChangesAsync();
        logger.LogInformation("Seeded advanced feature data for tenant {TenantId}", tenantId);
    }
}
