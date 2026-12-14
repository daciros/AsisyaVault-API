using AsisyaVault_API.DTOs;
using FluentValidation;

namespace AsisyaVault_API.Validators;

public class UpdateCategoryValidator : AbstractValidator<UpdateCategoryDto>
{
    public UpdateCategoryValidator()
    {
        RuleFor(x => x.CategoryName).NotEmpty().MinimumLength(2).MaximumLength(100);
        RuleFor(x => x.Description).MaximumLength(500);
    }
}

public class CreateSupplierValidator : AbstractValidator<CreateSupplierDto>
{
    public CreateSupplierValidator()
    {
        RuleFor(x => x.CompanyName).NotEmpty().MaximumLength(150);
        RuleFor(x => x.ContactName).MaximumLength(100);
        RuleFor(x => x.Country).MaximumLength(80);
    }
}

public class UpdateSupplierValidator : AbstractValidator<UpdateSupplierDto>
{
    public UpdateSupplierValidator()
    {
        RuleFor(x => x.CompanyName).NotEmpty().MaximumLength(150);
        RuleFor(x => x.ContactName).MaximumLength(100);
        RuleFor(x => x.Country).MaximumLength(80);
    }
}

public class CreateCustomerValidator : AbstractValidator<CreateCustomerDto>
{
    public CreateCustomerValidator()
    {
        RuleFor(x => x.CompanyName).NotEmpty().MaximumLength(150);
        RuleFor(x => x.ContactName).MaximumLength(100);
        RuleFor(x => x.Country).MaximumLength(80);
    }
}

public class UpdateCustomerValidator : AbstractValidator<UpdateCustomerDto>
{
    public UpdateCustomerValidator()
    {
        RuleFor(x => x.CompanyName).NotEmpty().MaximumLength(150);
        RuleFor(x => x.ContactName).MaximumLength(100);
        RuleFor(x => x.Country).MaximumLength(80);
    }
}

public class CreateEmployeeValidator : AbstractValidator<CreateEmployeeDto>
{
    public CreateEmployeeValidator()
    {
        RuleFor(x => x.FirstName).NotEmpty().MaximumLength(100);
        RuleFor(x => x.LastName).NotEmpty().MaximumLength(100);
    }
}

public class UpdateEmployeeValidator : AbstractValidator<UpdateEmployeeDto>
{
    public UpdateEmployeeValidator()
    {
        RuleFor(x => x.FirstName).NotEmpty().MaximumLength(100);
        RuleFor(x => x.LastName).NotEmpty().MaximumLength(100);
    }
}

public class CreateShipperValidator : AbstractValidator<CreateShipperDto>
{
    public CreateShipperValidator()
    {
        RuleFor(x => x.CompanyName).NotEmpty().MaximumLength(150);
        RuleFor(x => x.Phone).MaximumLength(40);
    }
}

public class UpdateShipperValidator : AbstractValidator<UpdateShipperDto>
{
    public UpdateShipperValidator()
    {
        RuleFor(x => x.CompanyName).NotEmpty().MaximumLength(150);
        RuleFor(x => x.Phone).MaximumLength(40);
    }
}

public class OrderDetailItemValidator : AbstractValidator<OrderDetailItemDto>
{
    public OrderDetailItemValidator()
    {
        RuleFor(x => x.ProductId).NotEmpty();
        RuleFor(x => x.UnitPrice).GreaterThan(0);
        RuleFor(x => x.Quantity).GreaterThan((short)0);
        RuleFor(x => x.Discount).InclusiveBetween(0f, 1f);
    }
}

public class CreateOrderValidator : AbstractValidator<CreateOrderDto>
{
    public CreateOrderValidator()
    {
        RuleFor(x => x.Freight).GreaterThanOrEqualTo(0).When(x => x.Freight.HasValue);
        RuleForEach(x => x.Details).SetValidator(new OrderDetailItemValidator()).When(x => x.Details is not null);
    }
}

public class UpdateOrderValidator : AbstractValidator<UpdateOrderDto>
{
    public UpdateOrderValidator()
    {
        RuleFor(x => x.Freight).GreaterThanOrEqualTo(0).When(x => x.Freight.HasValue);
        RuleForEach(x => x.Details).SetValidator(new OrderDetailItemValidator()).When(x => x.Details is not null);
    }
}
