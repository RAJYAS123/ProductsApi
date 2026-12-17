namespace ProductsApi.Models;

public class ProductImageUploadResponse
{
    public int ProductId { get; set; }
    public string ImageUrl { get; set; } = string.Empty;
    public string FileName { get; set; } = string.Empty;
}
