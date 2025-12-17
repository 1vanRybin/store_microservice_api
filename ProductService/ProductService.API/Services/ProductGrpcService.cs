using Grpc.Core;
using ProductService.Application.DTOs;
using ProductService.Application.Interfaces;
using ProductService.Protos;

namespace ProductService.API.Services;

public class ProductGrpcService : ProductService.Protos.ProductService.ProductServiceBase
{
    private readonly IProductService _productService;

    public ProductGrpcService(IProductService productService)
    {
        _productService = productService;
    }

    public override async Task<ProductResponse> GetProduct(GetProductRequest request, ServerCallContext context)
    {
        var product = await _productService.GetProductByIdAsync(request.Id, context.CancellationToken);
        if (product != null)
        {
            return new ProductResponse
            {
                Id = product.Id,
                Name = product.Name,
                Price = (double)product.Price,
                Description = product.Description,
                Stock = product.Stock
            };
        }

        throw new RpcException(new Status(StatusCode.NotFound, $"Product with id {request.Id} not found"));
    }

    public override async Task<GetAllProductsResponse> GetAllProducts(GetAllProductsRequest request, ServerCallContext context)
    {
        var products = await _productService.GetAllProductsAsync(context.CancellationToken);
        var response = new GetAllProductsResponse();
        response.Products.AddRange(products.Select(p => new ProductResponse
        {
            Id = p.Id,
            Name = p.Name,
            Price = (double)p.Price,
            Description = p.Description,
            Stock = p.Stock
        }));

        return response;
    }

    public override async Task<GetProductsBatchResponse> GetProductsBatch(GetProductsBatchRequest request, ServerCallContext context)
    {
        var products = await _productService.GetProductsByIdsAsync(request.Ids, context.CancellationToken);
        var response = new GetProductsBatchResponse();
        response.Products.AddRange(products.Select(p => new ProductResponse
        {
            Id = p.Id,
            Name = p.Name,
            Price = (double)p.Price,
            Description = p.Description,
            Stock = p.Stock
        }));

        return response;
    }
}

