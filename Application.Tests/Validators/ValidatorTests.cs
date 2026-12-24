using Application.DTOs;
using Application.Validators;
using Domain.Filters;

namespace Application.Tests.Validators;

public class ValidatorTests
{
    private static ProductDto Product(Action<ProductDto>? change = null)
    {
        var dto = new ProductDto
        {
            CategoryId = 1, Title = "Car", Description = "Good", Price = 10, City = "Dushanbe", Address = "Rudaki 1"
        };
        change?.Invoke(dto);
        return dto;
    }

    public static TheoryData<string, ProductDto> InvalidProducts => new()
    {
        { nameof(ProductDto.CategoryId), Product(p => p.CategoryId = 0) },
        { nameof(ProductDto.Title), Product(p => p.Title = null) },
        { nameof(ProductDto.Title), Product(p => p.Title = "a") },
        { nameof(ProductDto.Title), Product(p => p.Title = new string('a', 151)) },
        { nameof(ProductDto.Description), Product(p => p.Description = " ") },
        { nameof(ProductDto.Price), Product(p => p.Price = 0) },
        { nameof(ProductDto.Price), Product(p => p.Price = 1000000000) },
        { nameof(ProductDto.City), Product(p => p.City = "") },
        { nameof(ProductDto.Address), Product(p => p.Address = new string('a', 251)) }
    };

    [Theory]
    [MemberData(nameof(InvalidProducts))]
    public void Product_Invalid_ReportsOnlyThatProperty(string property, ProductDto dto)
    {
        var result = new ProductDtoValidator().Validate(dto);

        Assert.False(result.IsValid);
        Assert.All(result.Errors, error => Assert.Equal(property, error.PropertyName));
    }

    [Fact]
    public void Product_Valid_Passes()
        => Assert.True(new ProductDtoValidator().Validate(Product()).IsValid);

    [Theory]
    [InlineData("Cars", null, true)]
    [InlineData("Cars", 1, true)]
    [InlineData("Cars", 0, false)]
    [InlineData("C", null, false)]
    [InlineData("", null, false)]
    public void Category_ChecksNameAndParent(string name, int? parentId, bool valid)
        => Assert.Equal(valid, new CategoryDtoValidator()
            .Validate(new CategoryDto { Name = name, ParentCategoryId = parentId }).IsValid);

    [Theory]
    [InlineData(1, "ok", true)]
    [InlineData(5, "ok", true)]
    [InlineData(0, "ok", false)]
    [InlineData(6, "ok", false)]
    [InlineData(3, " ", false)]
    public void Review_ChecksRatingAndComment(int rating, string comment, bool valid)
        => Assert.Equal(valid, new ReviewDtoValidator()
            .Validate(new ReviewDto { Rating = rating, Comment = comment }).IsValid);

    [Theory]
    [InlineData(null, null, true)]
    [InlineData(10, null, true)]
    [InlineData(null, 10, true)]
    [InlineData(10, 10, true)]
    [InlineData(11, 10, false)]
    public void ProductFilter_ChecksPriceRange(int? min, int? max, bool valid)
        => Assert.Equal(valid, new ProductFilterValidator()
            .Validate(new ProductFilter { MinPrice = min, MaxPrice = max }).IsValid);
}
