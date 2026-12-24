using Application.DTOs;
using FluentValidation;

namespace Application.Validators;

public class ProductDtoValidator : AbstractValidator<ProductDto>
{
    public ProductDtoValidator()
    {
        RuleFor(product => product.CategoryId).GreaterThan(0);
        RuleFor(product => product.Title).NotEmpty().Length(2, 150);
        RuleFor(product => product.Description).NotEmpty().MaximumLength(4000);
        RuleFor(product => product.Price).GreaterThan(0).LessThanOrEqualTo(999999999);
        RuleFor(product => product.City).NotEmpty().MaximumLength(100);
        RuleFor(product => product.Address).NotEmpty().MaximumLength(250);
    }
}
