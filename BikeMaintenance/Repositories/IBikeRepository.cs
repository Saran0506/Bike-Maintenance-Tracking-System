using BikeMaintenance.Models;

namespace BikeMaintenance.Repositories;

public interface IBikeRepository
{
    Task<IEnumerable<Bike>> GetAllAsync(string? ownerId = null);
    Task<Bike?> GetByIdAsync(int bikeId);
    Task<Bike?> GetByBikeNumberAsync(string bikeNumber);
    Task<Bike> AddAsync(Bike bike);
    Task UpdateAsync(Bike bike);
    Task DeleteAsync(Bike bike);
    Task<bool> HasHistoryAsync(int bikeId);
}
