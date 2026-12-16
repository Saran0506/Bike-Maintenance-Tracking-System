using BikeMaintenance.DTOs;
using BikeMaintenance.Models;
using FluentValidation;

namespace BikeMaintenance.Validators;

public class CreateSparePartRequestValidator : AbstractValidator<CreateSparePartRequest>
{
    public CreateSparePartRequestValidator()
    {
        RuleFor(x => x.ServiceRecordId).GreaterThan(0);
        RuleFor(x => x.PartType)
            .NotEmpty()
            .Must(p => Enum.TryParse<SparePartType>(p, ignoreCase: true, out _))
            .WithMessage($"PartType must be one of: {string.Join(", ", Enum.GetNames<SparePartType>())}.");
        RuleFor(x => x.PartName).NotEmpty().MaximumLength(120);
        RuleFor(x => x.Quantity).GreaterThan(0);
        RuleFor(x => x.UnitCost).GreaterThanOrEqualTo(0);
        RuleFor(x => x.WarrantyMonths).GreaterThan(0).When(x => x.WarrantyMonths.HasValue);
    }
}
