using BikeMaintenance.DTOs;
using BikeMaintenance.Models;
using FluentValidation;

namespace BikeMaintenance.Validators;

public class CreateBookingRequestValidator : AbstractValidator<CreateBookingRequest>
{
    public CreateBookingRequestValidator()
    {
        RuleFor(x => x.BikeId).GreaterThan(0);
        RuleFor(x => x.BookingDate)
            .Must(d => d.Date >= DateTime.Today)
            .WithMessage("BookingDate cannot be in the past.")
            .Must(d => d.DayOfWeek != DayOfWeek.Sunday)
            .WithMessage("Service center is closed on Sundays. Please choose Monday–Saturday.");
        RuleFor(x => x.ServiceType).NotEmpty().MaximumLength(100);
        RuleFor(x => x.Notes).MaximumLength(500).When(x => !string.IsNullOrWhiteSpace(x.Notes));
    }
}

public class UpdateBookingStatusRequestValidator : AbstractValidator<UpdateBookingStatusRequest>
{
    public UpdateBookingStatusRequestValidator()
    {
        RuleFor(x => x.BookingId).GreaterThan(0);
        RuleFor(x => x.Status)
            .NotEmpty()
            .Must(s => Enum.TryParse<BookingStatus>(s, ignoreCase: true, out _))
            .WithMessage($"Status must be one of: {string.Join(", ", Enum.GetNames<BookingStatus>())}.");
    }
}
