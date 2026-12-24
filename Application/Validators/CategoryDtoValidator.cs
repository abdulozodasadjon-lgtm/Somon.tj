using Application.DTOs;
using FluentValidation;

namespace Application.Validators;

public class CategoryDtoValidator : AbstractValidator<CategoryDto>
{
    public CategoryDtoValidator()
    {
        RuleFor(category => category.Name).NotEmpty().Length(2, 100);
        RuleFor(category => category.Description).MaximumLength(1000);
        RuleFor(category => category.ParentCategoryId).GreaterThan(0);
    }
}
