using AsisyaVault_API.DTOs;
using FluentValidation;

namespace AsisyaVault_API.Validators;

public class CreateProductValidator : AbstractValidator<CreateProductDto>
{
    public CreateProductValidator()
    {
        RuleFor(x => x.ProductName).NotEmpty().MinimumLength(3).MaximumLength(150);
        RuleFor(x => x.CategoryId).NotEmpty();
        RuleFor(x => x.UnitPrice).GreaterThan(0);
        RuleFor(x => x.UnitsInStock).GreaterThanOrEqualTo((short)0);
    }
}

public class UpdateProductValidator : AbstractValidator<UpdateProductDto>
{
    public UpdateProductValidator()
    {
        RuleFor(x => x.ProductName).NotEmpty().MinimumLength(3).MaximumLength(150);
        RuleFor(x => x.CategoryId).NotEmpty();
        RuleFor(x => x.UnitPrice).GreaterThan(0);
        RuleFor(x => x.UnitsInStock).GreaterThanOrEqualTo((short)0);
    }
}

public class BulkProductRequestValidator : AbstractValidator<BulkProductRequestDto>
{
    public BulkProductRequestValidator()
    {
        RuleFor(x => x.Count).InclusiveBetween(1, 500_000);
        RuleFor(x => x.CategoryId).NotEmpty();
    }
}
