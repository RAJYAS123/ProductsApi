using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using ProductsApi.Data;
using ProductsApi.Models;
using ProductsApi.Services;

namespace ProductsApi.Controllers;

[ApiController]
[Route("api/[controller]")]
public class ProductsController : ControllerBase
{
    private readonly AppDbContext _context;
    private readonly ProductExportService _exportService;
    private readonly ProductImageService _productImageService;

    public ProductsController(
        AppDbContext context,
        ProductExportService exportService,
        ProductImageService productImageService)
    {
        _context = context;
        _exportService = exportService;
        _productImageService = productImageService;
    }

    [HttpGet]
    public async Task<ActionResult<IEnumerable<Product>>> GetProducts()
    {
        return await _context.Products.ToListAsync();
    }

    [HttpGet("export/excel")]
    [Authorize(Roles = AppRoles.Admin)]
    public async Task<IActionResult> ExportToExcel()
    {
        var products = await _context.Products.OrderBy(p => p.Id).ToListAsync();
        var fileBytes = _exportService.ExportToExcel(products);
        var fileName = $"products-{DateTime.UtcNow:yyyyMMdd-HHmmss}.xlsx";

        return File(
            fileBytes,
            "application/vnd.openxmlformats-officedocument.spreadsheetml.sheet",
            fileName);
    }

    [HttpGet("export/pdf")]
    [Authorize(Roles = AppRoles.Admin)]
    public async Task<IActionResult> ExportToPdf()
    {
        var products = await _context.Products.OrderBy(p => p.Id).ToListAsync();
        var fileBytes = _exportService.ExportToPdf(products);
        var fileName = $"products-{DateTime.UtcNow:yyyyMMdd-HHmmss}.pdf";

        return File(fileBytes, "application/pdf", fileName);
    }

    [HttpPost("{id:int}/image")]
    [Authorize(Roles = AppRoles.Admin)]
    [RequestSizeLimit(5 * 1024 * 1024)]
    [RequestFormLimits(MultipartBodyLengthLimit = 5 * 1024 * 1024)]
    public async Task<ActionResult<ProductImageUploadResponse>> UploadProductImage(int id, IFormFile file)
    {
        var product = await _context.Products.FindAsync(id);
        if (product is null)
        {
            return NotFound();
        }

        var (relativeUrl, fileName, error) = await _productImageService.SaveProductImageAsync(
            id,
            file,
            product.ImageUrl);

        if (error is not null)
        {
            return BadRequest(new { message = error });
        }

        product.ImageUrl = relativeUrl;
        await _context.SaveChangesAsync();

        return Ok(new ProductImageUploadResponse
        {
            ProductId = product.Id,
            ImageUrl = relativeUrl!,
            FileName = fileName!
        });
    }

    [HttpDelete("{id:int}/image")]
    [Authorize(Roles = AppRoles.Admin)]
    public async Task<IActionResult> DeleteProductImage(int id)
    {
        var product = await _context.Products.FindAsync(id);
        if (product is null)
        {
            return NotFound();
        }

        if (string.IsNullOrEmpty(product.ImageUrl))
        {
            return NoContent();
        }

        _productImageService.DeletePhysicalFileIfExists(product.ImageUrl);
        product.ImageUrl = null;
        await _context.SaveChangesAsync();

        return NoContent();
    }

    [HttpGet("{id:int}")]
    public async Task<ActionResult<Product>> GetProduct(int id)
    {
        var product = await _context.Products.FindAsync(id);

        if (product == null)
        {
            return NotFound();
        }

        return product;
    }

    [HttpPost]
    [Authorize(Roles = AppRoles.Admin)]
    public async Task<ActionResult<Product>> CreateProduct(Product product)
    {
        _context.Products.Add(product);
        await _context.SaveChangesAsync();

        return CreatedAtAction(nameof(GetProduct), new { id = product.Id }, product);
    }

    [HttpPut("{id}")]
    [Authorize(Roles = AppRoles.Admin)]
    public async Task<IActionResult> UpdateProduct(int id, Product product)
    {
        if (id != product.Id)
        {
            return BadRequest();
        }

        _context.Entry(product).State = EntityState.Modified;

        try
        {
            await _context.SaveChangesAsync();
        }
        catch (DbUpdateConcurrencyException)
        {
            if (!await _context.Products.AnyAsync(p => p.Id == id))
            {
                return NotFound();
            }

            throw;
        }

        return NoContent();
    }

    [HttpDelete("{id}")]
    [Authorize(Roles = AppRoles.Admin)]
    public async Task<IActionResult> DeleteProduct(int id)
    {
        var product = await _context.Products.FindAsync(id);

        if (product == null)
        {
            return NotFound();
        }

        _productImageService.DeletePhysicalFileIfExists(product.ImageUrl);
        _context.Products.Remove(product);
        await _context.SaveChangesAsync();

        return NoContent();
    }
}
