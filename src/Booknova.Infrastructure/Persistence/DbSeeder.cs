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
            await db.Database.MigrateAsync();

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

        await SeedDemoDataAsync(db, tenant.Id, salon, logger);
        await EnsureDemoClientProfileAsync(db, tenant.Id, logger);

        logger.LogInformation("Demo credentials — owner: owner@booknova.dev | manager: manager@booknova.dev | employee: employee@booknova.dev | receptionist: receptionist@booknova.dev | client: client@booknova.dev | password: Booknova123!");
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
            return;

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
}
