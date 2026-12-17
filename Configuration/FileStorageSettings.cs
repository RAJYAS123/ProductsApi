namespace ProductsApi.Configuration;

public class FileStorageSettings
{
    public const string SectionName = "FileStorage";

    /// <summary>Folder on disk (relative to content root) where product images are stored.</summary>
    public string ProductImagesPath { get; set; } = "Uploads/Products";

    /// <summary>Public URL path segment (e.g. /uploads/products/file.jpg).</summary>
    public string ProductImagesRequestPath { get; set; } = "/uploads/products";

    public long MaxImageSizeBytes { get; set; } = 5 * 1024 * 1024;

    public string[] AllowedExtensions { get; set; } = [".jpg", ".jpeg", ".png", ".webp", ".gif"];
}
