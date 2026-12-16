using System.Diagnostics;
using System.Globalization;
using AsisyaVault_API.DTOs;
using AsisyaVault_API.Entities;
using AsisyaVault_API.Persistence.Repositories;

namespace AsisyaVault_API.Services;

public class ProductService : IProductService
{
    private readonly IProductRepository _productRepository;
    private readonly ICategoryRepository _categoryRepository;

    public ProductService(
        IProductRepository productRepository,
        ICategoryRepository categoryRepository)
    {
        _productRepository = productRepository;
        _categoryRepository = categoryRepository;
    }

    public async Task<ProductResponseDto> CreateAsync(CreateProductDto dto, CancellationToken ct)
    {
        var category = await _categoryRepository.GetByIdAsync(dto.CategoryId, ct)
            ?? throw new KeyNotFoundException($"La categoría '{dto.CategoryId}' no existe.");

        var product = new Product
        {
            ProductName = dto.ProductName.Trim(),
            CategoryId = category.CategoryId,
            SupplierId = dto.SupplierId,
            QuantityPerUnit = dto.QuantityPerUnit,
            UnitPrice = dto.UnitPrice,
            UnitsInStock = dto.UnitsInStock,
            UnitsOnOrder = 0,
            ReorderLevel = 0,
            Discontinued = dto.Discontinued,
            EncryptionKeyId = "layer4:default"
        };

        await _productRepository.AddAsync(product, ct);
        product.Category = category;
        return MapToDto(product);
    }

    public async Task<BulkProductResponseDto> BulkCreateAsync(BulkProductRequestDto dto, CancellationToken ct)
    {
        var category = await _categoryRepository.GetByIdAsync(dto.CategoryId, ct)
            ?? throw new KeyNotFoundException($"La categoría '{dto.CategoryId}' no existe.");

        var sw = Stopwatch.StartNew();
        var random = Random.Shared;
        var now = DateTime.UtcNow;

        IEnumerable<Product> GenerateProducts()
        {
            for (var i = 1; i <= dto.Count; i++)
            {
                yield return new Product
                {
                    ProductId = Guid.NewGuid().ToString(),
                    ProductName = $"{category.CategoryName} Node #{i:D6}",
                    CategoryId = category.CategoryId,
                    UnitPrice = Math.Round((decimal)(random.NextDouble() * 4900 + 100), 2),
                    UnitsInStock = (short)random.Next(0, 500),
                    UnitsOnOrder = (short)random.Next(0, 50),
                    ReorderLevel = 10,
                    Discontinued = false,
                    EncryptionKeyId = "layer4:bulk",
                    CreatedAt = now
                };
            }
        }

        await _productRepository.BulkInsertProductsAsync(GenerateProducts(), ct);
        sw.Stop();

        return new BulkProductResponseDto(dto.Count, category.CategoryId, sw.ElapsedMilliseconds);
    }

    public async Task<BulkImportResponseDto> BulkImportCsvAsync(Stream csvStream, string? defaultCategoryId, CancellationToken ct)
    {
        var sw = Stopwatch.StartNew();
        var now = DateTime.UtcNow;
        var (_, rows) = await CsvHelperUtil.ParseAsync(csvStream, ct);
        var errors = new List<string>();
        var validProducts = new List<Product>(rows.Count);

        for (var i = 0; i < rows.Count; i++)
        {
            var r = rows[i];
            var name = CsvHelperUtil.GetOptional(r, "ProductName", "Nombre");
            if (string.IsNullOrWhiteSpace(name))
            {
                errors.Add($"Fila #{i + 2}: ProductName es obligatorio.");
                continue;
            }

            var categoryId = CsvHelperUtil.GetOptional(r, "CategoryId", "CategoriaId") ?? defaultCategoryId;
            if (string.IsNullOrWhiteSpace(categoryId))
            {
                errors.Add($"Fila #{i + 2}: CategoryId es obligatorio (o seleccione una categoría por defecto).");
                continue;
            }

            decimal.TryParse(CsvHelperUtil.GetOptional(r, "UnitPrice", "Precio"), NumberStyles.Any, CultureInfo.InvariantCulture, out var price);
            short.TryParse(CsvHelperUtil.GetOptional(r, "UnitsInStock", "Stock"), NumberStyles.Integer, CultureInfo.InvariantCulture, out var stock);
            bool.TryParse(CsvHelperUtil.GetOptional(r, "Discontinued", "Descontinuado"), out var discontinued);

            validProducts.Add(new Product
            {
                ProductId = Guid.NewGuid().ToString(),
                ProductName = name,
                CategoryId = categoryId,
                UnitPrice = price,
                UnitsInStock = stock,
                UnitsOnOrder = 0,
                ReorderLevel = 10,
                Discontinued = discontinued,
                EncryptionKeyId = "layer4:bulk",
                CreatedAt = now
            });
        }

        if (validProducts.Count > 0)
            await _productRepository.BulkInsertProductsAsync(validProducts, ct);

        sw.Stop();
        return new BulkImportResponseDto(validProducts.Count, errors.Count, sw.ElapsedMilliseconds, errors);
    }

    public string GetCsvTemplate() =>
        string.Join("\n",
            "ProductName,UnitPrice,UnitsInStock,Discontinued,CategoryId",
            "Servidor Rack Dell PowerEdge R750,4850.00,15,false,",
            "Instancia Cloud Kubernetes Cluster Pro,1250.50,100,false,"
        ) + "\n";

    public async Task<PagedResultDto<ProductResponseDto>> GetPagedAsync(ProductFilterDto filter, CancellationToken ct)
    {
        var (items, totalCount) = await _productRepository.GetPagedAsync(filter, ct);
        var mapped = items.Select(MapToDto).ToList();
        return new PagedResultDto<ProductResponseDto>(
            mapped,
            totalCount,
            Math.Max(1, filter.Page),
            Math.Clamp(filter.Size, 1, 100));
    }

    public async Task<ProductResponseDto?> GetByIdAsync(string id, CancellationToken ct)
    {
        var product = await _productRepository.GetByIdWithCategoryAsync(id, ct);
        return product is null ? null : MapToDto(product);
    }

    public async Task<ProductResponseDto?> UpdateAsync(string id, UpdateProductDto dto, CancellationToken ct)
    {
        var product = await _productRepository.GetByIdTrackedAsync(id, ct);
        if (product is null)
            return null;

        var category = await _categoryRepository.GetByIdAsync(dto.CategoryId, ct)
            ?? throw new KeyNotFoundException($"La categoría '{dto.CategoryId}' no existe.");

        product.ProductName = dto.ProductName.Trim();
        product.CategoryId = category.CategoryId;
        product.SupplierId = dto.SupplierId;
        product.QuantityPerUnit = dto.QuantityPerUnit;
        product.UnitPrice = dto.UnitPrice;
        product.UnitsInStock = dto.UnitsInStock;
        product.Discontinued = dto.Discontinued;

        await _productRepository.UpdateAsync(product, ct);
        product.Category = category;
        return MapToDto(product);
    }

    public async Task<bool> DeleteAsync(string id, CancellationToken ct)
    {
        var product = await _productRepository.GetByIdTrackedAsync(id, ct);
        if (product is null)
            return false;

        await _productRepository.DeleteAsync(product, ct);
        return true;
    }

    private static ProductResponseDto MapToDto(Product p) =>
        new(
            p.ProductId,
            p.ProductName,
            p.CategoryId,
            p.Category?.CategoryName,
            p.Category?.Picture is not null ? Convert.ToBase64String(p.Category.Picture) : null,
            p.UnitPrice ?? 0m,
            p.UnitsInStock ?? 0,
            p.Discontinued
        );
}
