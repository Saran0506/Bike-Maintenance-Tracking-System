using System.Security.Claims;
using BikeMaintenance.Data;
using BikeMaintenance.DTOs;
using BikeMaintenance.Models;
using BikeMaintenance.Services;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;

namespace BikeMaintenance.Controllers;

[ApiController]
[Route("api/spare-parts")]
[Authorize]
public class SparePartsController : ControllerBase
{
    private readonly AppDbContext _db;
    private readonly IExpenseService _expenseService;

    public SparePartsController(AppDbContext db, IExpenseService expenseService)
    {
        _db = db;
        _expenseService = expenseService;
    }

    [HttpPost]
    [Authorize(Roles = $"{AppRoles.Mechanic},{AppRoles.ServiceAdmin}")]
    public async Task<ActionResult<SparePartResponse>> AddSparePart([FromBody] CreateSparePartRequest request)
    {
        var record = await _db.ServiceRecords
            .Include(sr => sr.Bike)
            .FirstOrDefaultAsync(sr => sr.ServiceRecordId == request.ServiceRecordId);

        if (record is null)
        {
            return NotFound(new { message = "Service record not found." });
        }

        var currentUserId = User.FindFirstValue(ClaimTypes.NameIdentifier)!;
        if (!User.IsInRole(AppRoles.ServiceAdmin) && record.MechanicId != currentUserId)
        {
            return Forbid();
        }

        var sparePart = new SparePart
        {
            ServiceRecordId = request.ServiceRecordId,
            PartType = Enum.Parse<SparePartType>(request.PartType, ignoreCase: true),
            PartName = request.PartName.Trim(),
            Quantity = request.Quantity,
            UnitCost = request.UnitCost,
            ReplacedDate = (request.ReplacedDate ?? record.ServiceDate).Date,
            WarrantyMonths = request.WarrantyMonths
        };

        _db.SpareParts.Add(sparePart);
        await _db.SaveChangesAsync();
        await _expenseService.SyncForServiceRecordAsync(sparePart.ServiceRecordId);

        sparePart.ServiceRecord = record;
        return CreatedAtAction(nameof(GetAll), new { serviceRecordId = sparePart.ServiceRecordId }, ToResponse(sparePart));
    }

    [HttpGet]
    [Authorize(Roles = $"{AppRoles.Customer},{AppRoles.Mechanic},{AppRoles.ServiceAdmin}")]
    public async Task<ActionResult<IEnumerable<SparePartResponse>>> GetAll(
        [FromQuery] int? bikeId = null,
        [FromQuery] int? serviceRecordId = null,
        [FromQuery] string? partType = null)
    {
        var currentUserId = User.FindFirstValue(ClaimTypes.NameIdentifier)!;
        var isAdmin = User.IsInRole(AppRoles.ServiceAdmin);
        var isMechanic = User.IsInRole(AppRoles.Mechanic);

        var query = _db.SpareParts
            .Include(sp => sp.ServiceRecord).ThenInclude(sr => sr!.Bike)
            .AsNoTracking();

        if (!isAdmin)
        {
            if (isMechanic)
            {
                query = query.Where(sp => sp.ServiceRecord != null && sp.ServiceRecord.MechanicId == currentUserId);
            }
            else
            {
                query = query.Where(sp => sp.ServiceRecord != null && sp.ServiceRecord.Bike != null && sp.ServiceRecord.Bike.OwnerId == currentUserId);
            }
        }

        if (bikeId.HasValue)
        {
            query = query.Where(sp => sp.ServiceRecord != null && sp.ServiceRecord.BikeId == bikeId.Value);
        }

        if (serviceRecordId.HasValue)
        {
            query = query.Where(sp => sp.ServiceRecordId == serviceRecordId.Value);
        }

        if (!string.IsNullOrWhiteSpace(partType))
        {
            if (!Enum.TryParse<SparePartType>(partType, ignoreCase: true, out var parsedType))
            {
                return BadRequest(new { message = $"Invalid partType '{partType}'." });
            }
            query = query.Where(sp => sp.PartType == parsedType);
        }

        var parts = await query.OrderByDescending(sp => sp.ReplacedDate).ToListAsync();
        return Ok(parts.Select(ToResponse));
    }

    [HttpDelete("{id:int}")]
    [Authorize(Roles = $"{AppRoles.Mechanic},{AppRoles.ServiceAdmin}")]
    public async Task<IActionResult> Delete(int id)
    {
        var part = await _db.SpareParts
            .Include(sp => sp.ServiceRecord)
            .FirstOrDefaultAsync(sp => sp.SparePartId == id);

        if (part is null)
        {
            return NotFound(new { message = "Spare part record not found." });
        }

        var currentUserId = User.FindFirstValue(ClaimTypes.NameIdentifier)!;
        if (!User.IsInRole(AppRoles.ServiceAdmin) && part.ServiceRecord?.MechanicId != currentUserId)
        {
            return Forbid();
        }

        var serviceRecordId = part.ServiceRecordId;
        _db.SpareParts.Remove(part);
        await _db.SaveChangesAsync();
        await _expenseService.SyncForServiceRecordAsync(serviceRecordId);
        return NoContent();
    }

    private static SparePartResponse ToResponse(SparePart sp) =>
        new(
            sp.SparePartId,
            sp.ServiceRecordId,
            sp.ServiceRecord?.BikeId ?? 0,
            sp.ServiceRecord?.Bike?.BikeNumber ?? string.Empty,
            sp.PartType.ToString(),
            sp.PartName,
            sp.Quantity,
            sp.UnitCost,
            sp.Quantity * sp.UnitCost,
            sp.ReplacedDate,
            sp.WarrantyMonths
        );
}
