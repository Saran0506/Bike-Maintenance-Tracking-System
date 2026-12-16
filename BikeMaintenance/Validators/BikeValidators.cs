using BikeMaintenance.DTOs;
using FluentValidation;

namespace BikeMaintenance.Validators;

public class CreateBikeRequestValidator : AbstractValidator<CreateBikeRequest>
{
    public CreateBikeRequestValidator()
    {
        RuleFor(x => x.BikeNumber).NotEmpty().MaximumLength(30);
        RuleFor(x => x.Brand).NotEmpty().MaximumLength(60);
        RuleFor(x => x.Model).NotEmpty().MaximumLength(60);
        RuleFor(x => x.PurchaseDate).LessThanOrEqualTo(_ => DateTime.UtcNow.Date.AddDays(1))
            .WithMessage("PurchaseDate cannot be in the far future.");
        RuleFor(x => x.InsuranceExpiryDate)
            .GreaterThanOrEqualTo(x => x.PurchaseDate)
            .When(x => x.InsuranceExpiryDate.HasValue)
            .WithMessage("InsuranceExpiryDate cannot be earlier than PurchaseDate.");
        RuleFor(x => x.RcExpiryDate)
            .GreaterThanOrEqualTo(x => x.PurchaseDate)
            .When(x => x.RcExpiryDate.HasValue)
            .WithMessage("RcExpiryDate cannot be earlier than PurchaseDate.");
    }
}

public class UpdateBikeRequestValidator : AbstractValidator<UpdateBikeRequest>
{
    public UpdateBikeRequestValidator()
    {
        RuleFor(x => x.BikeNumber).NotEmpty().MaximumLength(30);
        RuleFor(x => x.Brand).NotEmpty().MaximumLength(60);
        RuleFor(x => x.Model).NotEmpty().MaximumLength(60);
        RuleFor(x => x.PurchaseDate).LessThanOrEqualTo(_ => DateTime.UtcNow.Date.AddDays(1))
            .WithMessage("PurchaseDate cannot be in the far future.");
        RuleFor(x => x.InsuranceExpiryDate)
            .GreaterThanOrEqualTo(x => x.PurchaseDate)
            .When(x => x.InsuranceExpiryDate.HasValue)
            .WithMessage("InsuranceExpiryDate cannot be earlier than PurchaseDate.");
        RuleFor(x => x.RcExpiryDate)
            .GreaterThanOrEqualTo(x => x.PurchaseDate)
            .When(x => x.RcExpiryDate.HasValue)
            .WithMessage("RcExpiryDate cannot be earlier than PurchaseDate.");
    }
}
