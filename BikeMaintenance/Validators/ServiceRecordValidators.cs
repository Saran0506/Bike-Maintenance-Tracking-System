using BikeMaintenance.DTOs;
using BikeMaintenance.Models;
using FluentValidation;

namespace BikeMaintenance.Validators;

public class ServiceTaskInputValidator : AbstractValidator<ServiceTaskInput>
{
    public ServiceTaskInputValidator()
    {
        RuleFor(x => x.TaskType)
            .NotEmpty()
            .Must(t => Enum.TryParse<ServiceTaskType>(t, ignoreCase: true, out _))
            .WithMessage($"TaskType must be one of: {string.Join(", ", Enum.GetNames<ServiceTaskType>())}.");
        RuleFor(x => x.Description).MaximumLength(300).When(x => !string.IsNullOrWhiteSpace(x.Description));
        RuleFor(x => x.Cost).GreaterThanOrEqualTo(0);
    }
}

public class CreateServiceRecordRequestValidator : AbstractValidator<CreateServiceRecordRequest>
{
    public CreateServiceRecordRequestValidator()
    {
        RuleFor(x => x.BikeId).GreaterThan(0);
        RuleFor(x => x.LaborCost).GreaterThanOrEqualTo(0);
        RuleFor(x => x.OdometerKm).GreaterThanOrEqualTo(0).When(x => x.OdometerKm.HasValue);
        RuleFor(x => x.Notes).MaximumLength(1000).When(x => !string.IsNullOrWhiteSpace(x.Notes));
        RuleFor(x => x.Tasks).NotEmpty().WithMessage("At least one service task is required.");
        RuleForEach(x => x.Tasks).SetValidator(new ServiceTaskInputValidator());
    }
}

public class UpdateServiceRecordRequestValidator : AbstractValidator<UpdateServiceRecordRequest>
{
    public UpdateServiceRecordRequestValidator()
    {
        RuleFor(x => x.LaborCost).GreaterThanOrEqualTo(0);
        RuleFor(x => x.OdometerKm).GreaterThanOrEqualTo(0).When(x => x.OdometerKm.HasValue);
        RuleFor(x => x.Notes).MaximumLength(1000).When(x => !string.IsNullOrWhiteSpace(x.Notes));
        RuleFor(x => x.Tasks).NotEmpty().WithMessage("At least one service task is required.");
        RuleForEach(x => x.Tasks).SetValidator(new ServiceTaskInputValidator());
    }
}
