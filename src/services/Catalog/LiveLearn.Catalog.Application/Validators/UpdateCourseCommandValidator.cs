using System.Globalization;
using FluentValidation;
using LiveLearn.Catalog.Application.Commands;
using LiveLearn.Catalog.Application.Repositories;
using LiveLearn.Catalog.Domain.Entities;


namespace LiveLearn.Catalog.Application.Validators;

public sealed class UpdateCourseCommandValidator : AbstractValidator<UpdateCourseCommand>
{
    public UpdateCourseCommandValidator(ICategoryRepository categoryRepository)
    {

        RuleFor(x => x.CourseId).NotEmpty();
        RuleFor(x => x.Title).NotEmpty().MaximumLength(128);
        RuleFor(x => x.Description).NotEmpty().MaximumLength(2048);
        RuleFor(x => x.Price)
            .Must(price => price == 0 || price >= Course.MinimumPaidPrice)
            .WithMessage($"Price must be 0 (free) or at least {Course.MinimumPaidPrice.ToString("0.00", CultureInfo.InvariantCulture)}");
        RuleFor(course => course.CategoryId)
            .MustAsync(async (id, ct) => await categoryRepository.ExistsAsync(id, ct))
            .WithMessage("Category does not exist");
    }
}
