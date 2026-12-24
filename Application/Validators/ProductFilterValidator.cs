using Domain.Filters;
using FluentValidation;

namespace Application.Validators;

public class ProductFilterValidator : AbstractValidator<ProductFilter>
{
    public ProductFilterValidator()
    {
        RuleFor(filter => filter.MaxPrice)
            .GreaterThanOrEqualTo(filter => filter.MinPrice)
            .When(filter => filter.MinPrice.HasValue && filter.MaxPrice.HasValue)
            .WithMessage("MaxPrice must not be lower than MinPrice.");
    }
}
