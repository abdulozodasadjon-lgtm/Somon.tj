using Application.DTOs;
using FluentValidation;

namespace Application.Validators;

public class ReviewDtoValidator : AbstractValidator<ReviewDto>
{
    public ReviewDtoValidator()
    {
        RuleFor(review => review.Rating).InclusiveBetween(1, 5);
        RuleFor(review => review.Comment).NotEmpty().MaximumLength(2000);
    }
}
