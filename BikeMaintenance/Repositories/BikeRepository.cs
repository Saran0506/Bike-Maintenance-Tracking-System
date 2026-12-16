using BikeMaintenance.Data;
using BikeMaintenance.Models;
using Microsoft.EntityFrameworkCore;

namespace BikeMaintenance.Repositories;

/// <summary>
/// Entity Framework Core repository for <see cref="Bike"/> persistence.
/// </summary>
public class BikeRepository : IBikeRepository
{
    private readonly AppDbContext _db;

    public BikeRepository(AppDbContext db)
    {
        _db = db;
    }

    public async Task<IEnumerable<Bike>> GetAllAsync(string? ownerId = null)
    {
        var query = _db.Bikes.Include(b => b.Owner).Where(b => b.IsActive).AsNoTracking();
        if (!string.IsNullOrWhiteSpace(ownerId))
        {
            query = query.Where(b => b.OwnerId == ownerId);
        }

        return await query.OrderByDescending(b => b.CreatedAt).ToListAsync();
    }

    public async Task<Bike?> GetByIdAsync(int bikeId)
    {
        return await _db.Bikes.Include(b => b.Owner).FirstOrDefaultAsync(b => b.BikeId == bikeId && b.IsActive);
    }

    public async Task<Bike?> GetByBikeNumberAsync(string bikeNumber)
    {
        var normalized = bikeNumber.Trim().ToUpperInvariant();
        return await _db.Bikes.AsNoTracking()
            .FirstOrDefaultAsync(b => b.IsActive && b.BikeNumber.ToUpper() == normalized);
    }

    public async Task<Bike> AddAsync(Bike bike)
    {
        _db.Bikes.Add(bike);
        await _db.SaveChangesAsync();
        return bike;
    }

    public async Task UpdateAsync(Bike bike)
    {
        _db.Bikes.Update(bike);
        await _db.SaveChangesAsync();
    }

    public async Task DeleteAsync(Bike bike)
    {
        _db.Bikes.Remove(bike);
        await _db.SaveChangesAsync();
    }

    public async Task<bool> HasHistoryAsync(int bikeId)
    {
        return await _db.ServiceBookings.AnyAsync(sb => sb.BikeId == bikeId)
            || await _db.ServiceRecords.AnyAsync(sr => sr.BikeId == bikeId)
            || await _db.Expenses.AnyAsync(e => e.BikeId == bikeId);
    }
}
