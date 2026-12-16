using BikeMaintenance.DTOs;
using FluentValidation;

namespace BikeMaintenance.Validators;

public class AssignMechanicRequestValidator : AbstractValidator<AssignMechanicRequest>
{
    public AssignMechanicRequestValidator()
    {
        RuleFor(x => x.BookingId).GreaterThan(0);
        RuleFor(x => x.MechanicId).NotEmpty();
        RuleFor(x => x.Notes).MaximumLength(500).When(x => !string.IsNullOrWhiteSpace(x.Notes));
    }
}
