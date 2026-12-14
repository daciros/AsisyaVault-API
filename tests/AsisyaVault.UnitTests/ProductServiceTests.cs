using AsisyaVault_API.DTOs;
using AsisyaVault_API.Entities;
using AsisyaVault_API.Persistence.Repositories;
using AsisyaVault_API.Services;
using AsisyaVault_API.Validators;
using Moq;
using Xunit;

namespace AsisyaVault.UnitTests;

public class ProductServiceTests
{
    private readonly Mock<IProductRepository> _productRepo = new();
    private readonly Mock<ICategoryRepository> _categoryRepo = new();

    [Fact]
    public async Task CreateAsync_WhenCategoryExists_ShouldReturnMappedProductDto()
    {
        var category = new Category { CategoryId = "cat-1", CategoryName = "SERVIDORES" };
        _categoryRepo.Setup(r => r.GetByIdAsync("cat-1", It.IsAny<CancellationToken>()))
            .ReturnsAsync(category);

        var service = new ProductService(_productRepo.Object, _categoryRepo.Object);
        var dto = new CreateProductDto("Dell PowerEdge R750", "cat-1", 4200m, 10, false);

        var result = await service.CreateAsync(dto, CancellationToken.None);

        Assert.Equal("Dell PowerEdge R750", result.ProductName);
        Assert.Equal("SERVIDORES", result.CategoryName);
        Assert.Equal(4200m, result.UnitPrice);
        _productRepo.Verify(r => r.AddAsync(It.IsAny<Product>(), It.IsAny<CancellationToken>()), Times.Once);
    }

    [Fact]
    public async Task BulkCreateAsync_ShouldInvokeBulkInsertWithRequestedCount()
    {
        var category = new Category { CategoryId = "cat-cloud", CategoryName = "CLOUD" };
        _categoryRepo.Setup(r => r.GetByIdAsync("cat-cloud", It.IsAny<CancellationToken>()))
            .ReturnsAsync(category);

        var insertedCount = 0;
        _productRepo
            .Setup(r => r.BulkInsertProductsAsync(It.IsAny<IEnumerable<Product>>(), It.IsAny<CancellationToken>()))
            .Callback<IEnumerable<Product>, CancellationToken>((items, _) => insertedCount = items.Count())
            .Returns(Task.CompletedTask);

        var service = new ProductService(_productRepo.Object, _categoryRepo.Object);
        var result = await service.BulkCreateAsync(new BulkProductRequestDto(1000, "cat-cloud"), CancellationToken.None);

        Assert.Equal(1000, result.InsertedCount);
        Assert.Equal(1000, insertedCount);
    }

    [Fact]
    public async Task CreateProductValidator_WithInvalidPrice_ShouldFail()
    {
        var validator = new CreateProductValidator();
        var result = await validator.ValidateAsync(new CreateProductDto("AB", "", -5m, -1, false));

        Assert.False(result.IsValid);
        Assert.True(result.Errors.Count >= 3);
    }

    [Fact]
    public async Task LoginRequestValidator_WithWrongCriterio_ShouldFail()
    {
        var validator = new LoginRequestValidator();
        var result = await validator.ValidateAsync(new LoginRequestDto("admin", "Asisya2026!", "term-1", "otro"));

        Assert.False(result.IsValid);
    }
}
