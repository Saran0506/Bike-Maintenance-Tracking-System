using System.Security.Claims;
using BikeMaintenance.DTOs;
using BikeMaintenance.Models;
using BikeMaintenance.Repositories;
using BikeMaintenance.Services;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace BikeMaintenance.Controllers;

[ApiController]
[Route("api/[controller]")]
[Authorize(Roles = $"{AppRoles.Customer},{AppRoles.ServiceAdmin}")]
public class BikesController : ControllerBase
{
    private readonly IBikeRepository _bikeRepository;
    private readonly IReminderEvaluator _reminderEvaluator;

    public BikesController(IBikeRepository bikeRepository, IReminderEvaluator reminderEvaluator)
    {
        _bikeRepository = bikeRepository;
        _reminderEvaluator = reminderEvaluator;
    }

    [HttpGet]
    public async Task<ActionResult<IEnumerable<BikeResponse>>> GetBikes([FromQuery] string? ownerId = null)
    {
        var currentUserId = User.FindFirstValue(ClaimTypes.NameIdentifier)!;
        var isAdmin = User.IsInRole(AppRoles.ServiceAdmin);

        var targetOwnerId = isAdmin ? ownerId : currentUserId;
        var bikes = await _bikeRepository.GetAllAsync(targetOwnerId);

        return Ok(bikes.Select(ToResponse));
    }

    [HttpGet("{id:int}")]
    public async Task<ActionResult<BikeResponse>> GetBike(int id)
    {
        var bike = await _bikeRepository.GetByIdAsync(id);
        if (bike is null)
        {
            return NotFound(new { message = "Bike not found." });
        }

        if (!CanAccessBike(bike))
        {
            return Forbid();
        }

        return Ok(ToResponse(bike));
    }

    [HttpPost]
    [Authorize(Roles = AppRoles.Customer)]
    public async Task<ActionResult<BikeResponse>> CreateBike([FromBody] CreateBikeRequest request)
    {
        var currentUserId = User.FindFirstValue(ClaimTypes.NameIdentifier)!;
        var isAdmin = User.IsInRole(AppRoles.ServiceAdmin);

        var normalizedNumber = request.BikeNumber.Trim().ToUpperInvariant();
        var existing = await _bikeRepository.GetByBikeNumberAsync(normalizedNumber);
        if (existing is not null)
        {
            return Conflict(new { message = $"Bike number '{normalizedNumber}' is already registered." });
        }

        var ownerId = isAdmin && !string.IsNullOrWhiteSpace(request.OwnerId)
            ? request.OwnerId
            : currentUserId;

        var bike = new Bike
        {
            OwnerId = ownerId,
            BikeNumber = normalizedNumber,
            Brand = request.Brand.Trim(),
            Model = request.Model.Trim(),
            PurchaseDate = request.PurchaseDate.Date,
            InsuranceExpiryDate = request.InsuranceExpiryDate?.Date,
            RcExpiryDate = request.RcExpiryDate?.Date
        };

        await _bikeRepository.AddAsync(bike);
        await _reminderEvaluator.EvaluateAndNotifyAsync();
        var created = await _bikeRepository.GetByIdAsync(bike.BikeId) ?? bike;

        return CreatedAtAction(nameof(GetBike), new { id = created.BikeId }, ToResponse(created));
    }

    [HttpPut("{id:int}")]
    [Authorize(Roles = AppRoles.Customer)]
    public async Task<ActionResult<BikeResponse>> UpdateBike(int id, [FromBody] UpdateBikeRequest request)
    {
        var bike = await _bikeRepository.GetByIdAsync(id);
        if (bike is null)
        {
            return NotFound(new { message = "Bike not found." });
        }

        if (!CanAccessBike(bike))
        {
            return Forbid();
        }

        var normalizedNumber = request.BikeNumber.Trim().ToUpperInvariant();
        var duplicate = await _bikeRepository.GetByBikeNumberAsync(normalizedNumber);
        if (duplicate is not null && duplicate.BikeId != id)
        {
            return Conflict(new { message = $"Bike number '{normalizedNumber}' is already registered." });
        }

        bike.BikeNumber = normalizedNumber;
        bike.Brand = request.Brand.Trim();
        bike.Model = request.Model.Trim();
        bike.PurchaseDate = request.PurchaseDate.Date;
        bike.InsuranceExpiryDate = request.InsuranceExpiryDate?.Date;
        bike.RcExpiryDate = request.RcExpiryDate?.Date;

        await _bikeRepository.UpdateAsync(bike);
        await _reminderEvaluator.EvaluateAndNotifyAsync();
        return Ok(ToResponse(bike));
    }

    [HttpDelete("{id:int}")]
    [Authorize(Roles = AppRoles.Customer)]
    public async Task<IActionResult> DeleteBike(int id)
    {
        var bike = await _bikeRepository.GetByIdAsync(id);
        if (bike is null)
        {
            return NotFound(new { message = "Bike not found." });
        }

        if (!CanAccessBike(bike))
        {
            return Forbid();
        }

        if (await _bikeRepository.HasHistoryAsync(id))
        {
            bike.IsActive = false;
            await _bikeRepository.UpdateAsync(bike);
            return NoContent();
        }

        await _bikeRepository.DeleteAsync(bike);
        return NoContent();
    }

    private bool CanAccessBike(Bike bike)
    {
        var currentUserId = User.FindFirstValue(ClaimTypes.NameIdentifier);
        return User.IsInRole(AppRoles.ServiceAdmin) || bike.OwnerId == currentUserId;
    }

    private static (string Status, int? DaysRemaining) GetExpiryStatus(DateTime? expiryDate)
    {
        if (!expiryDate.HasValue)
        {
            return ("NotSet", null);
        }

        var days = (expiryDate.Value.Date - DateTime.UtcNow.Date).Days;
        if (days < 0) return ("Expired", days);
        if (days <= 30) return ("ExpiringSoon", days);
        return ("Valid", days);
    }

    private static BikeResponse ToResponse(Bike bike)
    {
        var (insStatus, insDays) = GetExpiryStatus(bike.InsuranceExpiryDate);
        var (rcStatus, rcDays) = GetExpiryStatus(bike.RcExpiryDate);

        return new(
            bike.BikeId,
            bike.OwnerId,
            bike.Owner?.FullName ?? string.Empty,
            bike.BikeNumber,
            bike.Brand,
            bike.Model,
            bike.PurchaseDate,
            bike.InsuranceExpiryDate,
            insStatus,
            insDays,
            bike.RcExpiryDate,
            rcStatus,
            rcDays,
            bike.CreatedAt
        );
    }
}
