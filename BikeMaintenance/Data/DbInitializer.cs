using BikeMaintenance.Models;
using BikeMaintenance.Services;
using Microsoft.AspNetCore.Identity;
using Microsoft.EntityFrameworkCore;

namespace BikeMaintenance.Data;

/// <summary>
/// Applies pending migrations and seeds default roles, demo accounts, and initial sample data.
/// </summary>
public static class DbInitializer
{
    public static async Task SeedAsync(IServiceProvider serviceProvider)
    {
        using var scope = serviceProvider.CreateScope();
        var db = scope.ServiceProvider.GetRequiredService<AppDbContext>();
        await db.Database.MigrateAsync();

        var roleManager = scope.ServiceProvider.GetRequiredService<RoleManager<IdentityRole>>();
        foreach (var role in AppRoles.All)
        {
            if (!await roleManager.RoleExistsAsync(role))
            {
                await roleManager.CreateAsync(new IdentityRole(role));
            }
        }

        var userManager = scope.ServiceProvider.GetRequiredService<UserManager<ApplicationUser>>();

        var admin = await EnsureUserAsync(userManager, "admin@bikemaintenance.local", "Admin@123", "System Service Admin", AppRoles.ServiceAdmin);
        var customer = await EnsureUserAsync(userManager, "customer@bikemaintenance.local", "Customer@123", "Demo Customer", AppRoles.Customer);
        var mechanic = await EnsureUserAsync(userManager, "mechanic@bikemaintenance.local", "Mechanic@123", "Demo Mechanic", AppRoles.Mechanic, "Engine & Brakes");

        if (!await db.Bikes.AnyAsync())
        {
            var today = DateTime.UtcNow.Date;
            var bike = new Bike
            {
                OwnerId = customer.Id,
                BikeNumber = "KA01DEMO01",
                Brand = "Royal Enfield",
                Model = "Classic 350",
                PurchaseDate = today.AddYears(-1),
                InsuranceExpiryDate = today.AddDays(15),
                RcExpiryDate = today.AddYears(10)
            };
            db.Bikes.Add(bike);
            await db.SaveChangesAsync();

            var completedBooking = new ServiceBooking
            {
                BikeId = bike.BikeId,
                CustomerId = customer.Id,
                BookingDate = today.AddDays(-10),
                ServiceType = "General Service",
                Notes = "Periodic 5000km service",
                Status = BookingStatus.Completed
            };
            db.ServiceBookings.Add(completedBooking);
            await db.SaveChangesAsync();

            var record = new ServiceRecord
            {
                BookingId = completedBooking.BookingId,
                BikeId = bike.BikeId,
                MechanicId = mechanic.Id,
                ServiceDate = today.AddDays(-10),
                NextServiceDate = today.AddDays(80),
                OdometerKm = 5120,
                LaborCost = 500,
                Notes = "All fluids and brakes inspected.",
                IsReviewedByAdmin = true,
                ReviewedByAdminId = admin.Id,
                ReviewedAt = today.AddDays(-9),
                AdminReviewNotes = "Verified and shared with customer.",
                Tasks =
                [
                    new ServiceTask { TaskType = ServiceTaskType.OilChange, Description = "Synthetic engine oil", Cost = 700, IsCompleted = true },
                    new ServiceTask { TaskType = ServiceTaskType.ChainLubrication, Description = "Chain clean & lube", Cost = 200, IsCompleted = true }
                ]
            };
            db.ServiceRecords.Add(record);
            await db.SaveChangesAsync();

            db.SpareParts.Add(new SparePart
            {
                ServiceRecordId = record.ServiceRecordId,
                PartType = SparePartType.AirFilter,
                PartName = "OEM Air Filter",
                Quantity = 1,
                UnitCost = 350,
                ReplacedDate = today.AddDays(-10)
            });
            await db.SaveChangesAsync();

            var expenseService = scope.ServiceProvider.GetRequiredService<IExpenseService>();
            await expenseService.SyncForServiceRecordAsync(record.ServiceRecordId);

            var nextSlot = today.AddDays(3);
            if (nextSlot.DayOfWeek == DayOfWeek.Sunday) nextSlot = nextSlot.AddDays(1);

            db.ServiceBookings.Add(new ServiceBooking
            {
                BikeId = bike.BikeId,
                CustomerId = customer.Id,
                BookingDate = nextSlot,
                ServiceType = "Brake Service",
                Notes = "Front brake pad checkup",
                Status = BookingStatus.Pending
            });
            await db.SaveChangesAsync();

            var reminderEvaluator = scope.ServiceProvider.GetRequiredService<IReminderEvaluator>();
            await reminderEvaluator.EvaluateAndNotifyAsync();
        }
    }

    private static async Task<ApplicationUser> EnsureUserAsync(
        UserManager<ApplicationUser> userManager,
        string email,
        string password,
        string fullName,
        string role,
        string? specialization = null)
    {
        var user = await userManager.FindByEmailAsync(email);
        if (user is not null) return user;

        user = new ApplicationUser
        {
            UserName = email,
            Email = email,
            FullName = fullName,
            Specialization = specialization,
            EmailConfirmed = true
        };

        var result = await userManager.CreateAsync(user, password);
        if (result.Succeeded)
        {
            await userManager.AddToRoleAsync(user, role);
        }

        return user;
    }
}
