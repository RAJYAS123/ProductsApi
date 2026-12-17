using Microsoft.Extensions.Options;
using ProductsApi.Configuration;

namespace ProductsApi.Services;

public class ProductImageService
{
    private readonly FileStorageSettings _settings;
    private readonly string _absoluteStoragePath;
    private readonly ILogger<ProductImageService> _logger;

    public ProductImageService(
        IOptions<FileStorageSettings> options,
        IWebHostEnvironment environment,
        ILogger<ProductImageService> logger)
    {
        _settings = options.Value;
        _logger = logger;

        var relative = _settings.ProductImagesPath.Trim('/', '\\');
        _absoluteStoragePath = Path.Combine(environment.ContentRootPath, relative);
        Directory.CreateDirectory(_absoluteStoragePath);
    }

    public string PublicRequestPath => _settings.ProductImagesRequestPath.TrimEnd('/');

    public async Task<(string? RelativeUrl, string? FileName, string? Error)> SaveProductImageAsync(
        int productId,
        IFormFile file,
        string? previousImageUrl,
        CancellationToken cancellationToken = default)
    {
        if (file.Length == 0)
        {
            return (null, null, "No file uploaded.");
        }

        if (file.Length > _settings.MaxImageSizeBytes)
        {
            var maxMb = _settings.MaxImageSizeBytes / (1024 * 1024);
            return (null, null, $"Image must be {maxMb} MB or smaller.");
        }

        var extension = Path.GetExtension(file.FileName).ToLowerInvariant();
        if (!_settings.AllowedExtensions.Contains(extension, StringComparer.OrdinalIgnoreCase))
        {
            return (null, null, $"Allowed types: {string.Join(", ", _settings.AllowedExtensions)}.");
        }

        var storedFileName = $"product-{productId}-{Guid.NewGuid():N}{extension}";
        var fullPath = Path.Combine(_absoluteStoragePath, storedFileName);

        await using (var stream = new FileStream(fullPath, FileMode.CreateNew))
        {
            await file.CopyToAsync(stream, cancellationToken);
        }

        var relativeUrl = $"{PublicRequestPath}/{storedFileName}";
        DeletePhysicalFileIfExists(previousImageUrl);

        _logger.LogInformation("Saved product image {FileName} for product {ProductId}", storedFileName, productId);

        return (relativeUrl, storedFileName, null);
    }

    public void DeletePhysicalFileIfExists(string? imageUrl)
    {
        if (string.IsNullOrWhiteSpace(imageUrl))
        {
            return;
        }

        var fileName = Path.GetFileName(imageUrl);
        if (string.IsNullOrWhiteSpace(fileName))
        {
            return;
        }

        var fullPath = Path.Combine(_absoluteStoragePath, fileName);
        if (File.Exists(fullPath))
        {
            File.Delete(fullPath);
            _logger.LogInformation("Deleted product image file {FileName}", fileName);
        }
    }
}
