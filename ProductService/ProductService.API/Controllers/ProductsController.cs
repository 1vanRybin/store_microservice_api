using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using ProductService.Application.DTOs;
using ProductService.Application.Interfaces;

namespace ProductService.API.Controllers;

[ApiController]
[Route("api/[controller]")]
[Authorize]
public class ProductsController : ControllerBase
{
    private readonly IProductService _productService;
    private readonly ILogger<ProductsController> _logger;

    public ProductsController(IProductService productService, ILogger<ProductsController> logger)
    {
        _productService = productService;
        _logger = logger;
    }

    [HttpGet("{id}")]
    public async Task<ActionResult<ProductDto>> GetProduct(int id, CancellationToken cancellationToken)
    {
        _logger.LogInformation("Getting product {ProductId}", id);
        var product = await _productService.GetProductByIdAsync(id, cancellationToken);
        if (product == null)
        {
            return NotFound();
        }
        return Ok(product);
    }

    [HttpGet]
    public async Task<ActionResult<IEnumerable<ProductDto>>> GetAllProducts(CancellationToken cancellationToken)
    {
        _logger.LogInformation("Getting all products");
        var products = await _productService.GetAllProductsAsync(cancellationToken);
        return Ok(products);
    }

    [HttpGet("batch")]
    public async Task<ActionResult<IEnumerable<ProductDto>>> GetProductsBatch([FromQuery] int[] ids, CancellationToken cancellationToken)
    {
        _logger.LogInformation("Getting products batch: {ProductIds}", string.Join(",", ids));
        var products = await _productService.GetProductsByIdsAsync(ids, cancellationToken);
        return Ok(products);
    }

    [HttpPost]
    public async Task<ActionResult<ProductDto>> CreateProduct([FromBody] ProductDto productDto, CancellationToken cancellationToken)
    {
        _logger.LogInformation("Creating product {ProductName}", productDto.Name);
        var createdProduct = await _productService.CreateProductAsync(productDto, cancellationToken);
        return CreatedAtAction(nameof(GetProduct), new { id = createdProduct.Id }, createdProduct);
    }

    [HttpPut("{id}")]
    public async Task<IActionResult> UpdateProduct(int id, [FromBody] ProductDto productDto, CancellationToken cancellationToken)
    {
        if (id != productDto.Id)
        {
            return BadRequest();
        }

        _logger.LogInformation("Updating product {ProductId}", id);
        await _productService.UpdateProductAsync(productDto, cancellationToken);
        return NoContent();
    }

    [HttpDelete("{id}")]
    public async Task<IActionResult> DeleteProduct(int id, CancellationToken cancellationToken)
    {
        _logger.LogInformation("Deleting product {ProductId}", id);
        await _productService.DeleteProductAsync(id, cancellationToken);
        return NoContent();
    }
}

