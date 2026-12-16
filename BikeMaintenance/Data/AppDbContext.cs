using BikeMaintenance.Models;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Identity.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore;

namespace BikeMaintenance.Data;

/// <summary>
/// Entity Framework Core database context for the Bike Maintenance Tracking System.
/// </summary>
public class AppDbContext : IdentityDbContext<ApplicationUser>
{
    public AppDbContext(DbContextOptions<AppDbContext> options) : base(options)
    {
    }

    public DbSet<Bike> Bikes => Set<Bike>();
    public DbSet<ServiceBooking> ServiceBookings => Set<ServiceBooking>();
    public DbSet<MechanicAssignment> MechanicAssignments => Set<MechanicAssignment>();
    public DbSet<ServiceRecord> ServiceRecords => Set<ServiceRecord>();
    public DbSet<ServiceTask> ServiceTasks => Set<ServiceTask>();
    public DbSet<SparePart> SpareParts => Set<SparePart>();
    public DbSet<Expense> Expenses => Set<Expense>();
    public DbSet<Notification> Notifications => Set<Notification>();

    protected override void OnModelCreating(ModelBuilder builder)
    {
        base.OnModelCreating(builder);

        builder.Entity<ApplicationUser>().ToTable("Users");
        builder.Entity<IdentityRole>().ToTable("Roles");
        builder.Entity<IdentityUserRole<string>>().ToTable("UserRoles");

        builder.Entity<Bike>(entity =>
        {
            entity.ToTable("Bike");
            entity.HasKey(b => b.BikeId);
            entity.Property(b => b.BikeNumber).IsRequired().HasMaxLength(30);
            entity.Property(b => b.Brand).IsRequired().HasMaxLength(60);
            entity.Property(b => b.Model).IsRequired().HasMaxLength(60);
            entity.Property(b => b.IsActive).HasDefaultValue(true);
            entity.HasIndex(b => b.BikeNumber).IsUnique();

            entity.HasOne(b => b.Owner)
                  .WithMany()
                  .HasForeignKey(b => b.OwnerId)
                  .OnDelete(DeleteBehavior.Cascade);
        });

        builder.Entity<ServiceBooking>(entity =>
        {
            entity.ToTable("ServiceBooking");
            entity.HasKey(sb => sb.BookingId);
            entity.Property(sb => sb.ServiceType).IsRequired().HasMaxLength(100);
            entity.Property(sb => sb.Notes).HasMaxLength(500);
            entity.Property(sb => sb.RejectionReason).HasMaxLength(500);
            entity.Property(sb => sb.Status).HasConversion<string>().HasMaxLength(20);

            entity.HasOne(sb => sb.Bike)
                  .WithMany()
                  .HasForeignKey(sb => sb.BikeId)
                  .OnDelete(DeleteBehavior.Cascade);

            entity.HasOne(sb => sb.Customer)
                  .WithMany()
                  .HasForeignKey(sb => sb.CustomerId)
                  .OnDelete(DeleteBehavior.Restrict);
        });

        builder.Entity<MechanicAssignment>(entity =>
        {
            entity.ToTable("MechanicAssignment");
            entity.HasKey(ma => ma.AssignmentId);
            entity.Property(ma => ma.Notes).HasMaxLength(500);
            entity.HasIndex(ma => ma.BookingId).IsUnique();

            entity.HasOne(ma => ma.Booking)
                  .WithMany()
                  .HasForeignKey(ma => ma.BookingId)
                  .OnDelete(DeleteBehavior.Cascade);

            entity.HasOne(ma => ma.Mechanic)
                  .WithMany()
                  .HasForeignKey(ma => ma.MechanicId)
                  .OnDelete(DeleteBehavior.Restrict);

            entity.HasOne(ma => ma.AssignedByAdmin)
                  .WithMany()
                  .HasForeignKey(ma => ma.AssignedByAdminId)
                  .OnDelete(DeleteBehavior.Restrict);
        });

        builder.Entity<ServiceRecord>(entity =>
        {
            entity.ToTable("ServiceRecord");
            entity.HasKey(sr => sr.ServiceRecordId);
            entity.Property(sr => sr.LaborCost).HasColumnType("decimal(18,2)");
            entity.Property(sr => sr.Notes).HasMaxLength(1000);
            entity.Property(sr => sr.AdminReviewNotes).HasMaxLength(1000);

            entity.HasOne(sr => sr.Booking)
                  .WithMany()
                  .HasForeignKey(sr => sr.BookingId)
                  .OnDelete(DeleteBehavior.SetNull);

            entity.HasOne(sr => sr.Bike)
                  .WithMany()
                  .HasForeignKey(sr => sr.BikeId)
                  .OnDelete(DeleteBehavior.Cascade);

            entity.HasOne(sr => sr.Mechanic)
                  .WithMany()
                  .HasForeignKey(sr => sr.MechanicId)
                  .OnDelete(DeleteBehavior.Restrict);

            entity.HasOne(sr => sr.ReviewedByAdmin)
                  .WithMany()
                  .HasForeignKey(sr => sr.ReviewedByAdminId)
                  .OnDelete(DeleteBehavior.SetNull);
        });

        builder.Entity<ServiceTask>(entity =>
        {
            entity.ToTable("ServiceTask");
            entity.HasKey(st => st.ServiceTaskId);
            entity.Property(st => st.TaskType).HasConversion<string>().HasMaxLength(40);
            entity.Property(st => st.Description).HasMaxLength(300);
            entity.Property(st => st.Cost).HasColumnType("decimal(18,2)");

            entity.HasOne(st => st.ServiceRecord)
                  .WithMany(sr => sr.Tasks)
                  .HasForeignKey(st => st.ServiceRecordId)
                  .OnDelete(DeleteBehavior.Cascade);
        });

        builder.Entity<SparePart>(entity =>
        {
            entity.ToTable("SparePart");
            entity.HasKey(sp => sp.SparePartId);
            entity.Property(sp => sp.PartType).HasConversion<string>().HasMaxLength(30);
            entity.Property(sp => sp.PartName).IsRequired().HasMaxLength(120);
            entity.Property(sp => sp.UnitCost).HasColumnType("decimal(18,2)");

            entity.HasOne(sp => sp.ServiceRecord)
                  .WithMany()
                  .HasForeignKey(sp => sp.ServiceRecordId)
                  .OnDelete(DeleteBehavior.Cascade);
        });

        builder.Entity<Expense>(entity =>
        {
            entity.ToTable("Expense");
            entity.HasKey(e => e.ExpenseId);
            entity.HasIndex(e => e.ServiceRecordId).IsUnique();
            entity.Property(e => e.ServiceCost).HasColumnType("decimal(18,2)");
            entity.Property(e => e.PartsCost).HasColumnType("decimal(18,2)");
            entity.Property(e => e.TotalCost).HasColumnType("decimal(18,2)");

            entity.HasOne(e => e.ServiceRecord)
                  .WithMany()
                  .HasForeignKey(e => e.ServiceRecordId)
                  .OnDelete(DeleteBehavior.Cascade);

            entity.HasOne(e => e.Bike)
                  .WithMany()
                  .HasForeignKey(e => e.BikeId)
                  .OnDelete(DeleteBehavior.Cascade);

            entity.HasOne(e => e.Owner)
                  .WithMany()
                  .HasForeignKey(e => e.OwnerId)
                  .OnDelete(DeleteBehavior.Restrict);
        });

        builder.Entity<Notification>(entity =>
        {
            entity.ToTable("Notification");
            entity.HasKey(n => n.NotificationId);
            entity.Property(n => n.ReminderType).HasConversion<string>().HasMaxLength(30);
            entity.Property(n => n.Channel).HasConversion<string>().HasMaxLength(20);
            entity.Property(n => n.Title).IsRequired().HasMaxLength(150);
            entity.Property(n => n.Message).IsRequired().HasMaxLength(600);
            entity.Property(n => n.ReminderKey).HasMaxLength(120);
            entity.HasIndex(n => n.ReminderKey);

            entity.HasOne(n => n.User)
                  .WithMany()
                  .HasForeignKey(n => n.UserId)
                  .OnDelete(DeleteBehavior.Cascade);

            entity.HasOne(n => n.Bike)
                  .WithMany()
                  .HasForeignKey(n => n.BikeId)
                  .OnDelete(DeleteBehavior.SetNull);
        });
    }
}
