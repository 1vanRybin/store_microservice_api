using System.Net.Http.Json;
using System.Text.Json;
using Microsoft.Extensions.Caching.Distributed;
using Microsoft.Extensions.Logging;
using Microsoft.AspNetCore.Http;

namespace ApiGateway.Application.Services;

public class ProfileAggregationService
{
    private readonly IHttpClientFactory _httpClientFactory;
    private readonly IDistributedCache _cache;
    private readonly ILogger<ProfileAggregationService> _logger;
    private readonly IHttpContextAccessor _httpContextAccessor;

    public ProfileAggregationService(
        IHttpClientFactory httpClientFactory,
        IDistributedCache cache,
        ILogger<ProfileAggregationService> logger,
        IHttpContextAccessor httpContextAccessor)
    {
        _httpClientFactory = httpClientFactory;
        _cache = cache;
        _logger = logger;
        _httpContextAccessor = httpContextAccessor;
    }

    public async Task<ProfileResponse?> GetProfileAsync(int userId, CancellationToken cancellationToken = default)
    {
        _logger.LogInformation("Getting profile for user {UserId}", userId);

        var cacheKey = $"profile:{userId}";
        var cachedProfile = await _cache.GetStringAsync(cacheKey, cancellationToken);

        if (!string.IsNullOrEmpty(cachedProfile))
        {
            _logger.LogInformation("Returning cached profile for user {UserId}", userId);
            return JsonSerializer.Deserialize<ProfileResponse>(cachedProfile);
        }

        var userClient = _httpClientFactory.CreateClient("UserService");
        var orderClient = _httpClientFactory.CreateClient("OrderService");
        var productClient = _httpClientFactory.CreateClient("ProductService");

        // Передаем JWT токен из текущего запроса в микросервисы
        var authHeader = _httpContextAccessor.HttpContext?.Request.Headers["Authorization"].ToString();
        if (!string.IsNullOrEmpty(authHeader) && authHeader.StartsWith("Bearer ", StringComparison.OrdinalIgnoreCase))
        {
            var token = authHeader.Substring("Bearer ".Length).Trim();
            userClient.DefaultRequestHeaders.Authorization = 
                new System.Net.Http.Headers.AuthenticationHeaderValue("Bearer", token);
            orderClient.DefaultRequestHeaders.Authorization = 
                new System.Net.Http.Headers.AuthenticationHeaderValue("Bearer", token);
            productClient.DefaultRequestHeaders.Authorization = 
                new System.Net.Http.Headers.AuthenticationHeaderValue("Bearer", token);
        }

        User? userResponse = null;
        List<Order>? ordersResponse = null;

        try
        {
            var userTask = userClient.GetAsync($"/api/users/{userId}", cancellationToken);
            var ordersTask = orderClient.GetAsync($"/api/orders/user/{userId}", cancellationToken);

            await Task.WhenAll(userTask, ordersTask);

            if (userTask.Result.IsSuccessStatusCode)
            {
                userResponse = await userTask.Result.Content.ReadFromJsonAsync<User>(cancellationToken: cancellationToken);
            }
            else
            {
                _logger.LogWarning("User service returned {StatusCode} for user {UserId}", userTask.Result.StatusCode, userId);
            }

            if (ordersTask.Result.IsSuccessStatusCode)
            {
                ordersResponse = await ordersTask.Result.Content.ReadFromJsonAsync<List<Order>>(cancellationToken: cancellationToken);
            }
            else
            {
                _logger.LogWarning("Order service returned {StatusCode} for user {UserId}", ordersTask.Result.StatusCode, userId);
                ordersResponse = new List<Order>();
            }
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Error fetching data from services for user {UserId}", userId);
            if (userResponse == null)
            {
                return null;
            }
        }

        if (userResponse == null)
        {
            _logger.LogWarning("User {UserId} not found", userId);
            return null;
        }

        var productIds = ordersResponse?.Select(o => o.ProductId).Distinct().ToArray() ?? Array.Empty<int>();
        var products = new List<Product>();

        if (productIds.Length > 0)
        {
            try
            {
                var productIdsParam = string.Join("&ids=", productIds);
                var productsResponse = await productClient.GetAsync($"/api/products/batch?ids={productIdsParam}", cancellationToken);

                if (productsResponse.IsSuccessStatusCode)
                {
                    products = await productsResponse.Content.ReadFromJsonAsync<List<Product>>(cancellationToken: cancellationToken) ?? new List<Product>();
                }
                else
                {
                    _logger.LogWarning("Product service returned {StatusCode} for batch request", productsResponse.StatusCode);
                }
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Error fetching products for user {UserId}", userId);
            }
        }

        var enrichedOrders = ordersResponse?.Select(order =>
        {
            var product = products.FirstOrDefault(p => p.Id == order.ProductId);
            return new EnrichedOrder
            {
                Id = order.Id,
                ProductId = order.ProductId,
                ProductName = product?.Name ?? "Unknown",
                Quantity = order.Quantity,
                TotalPrice = order.TotalPrice,
                CreatedAt = order.CreatedAt
            };
        }).ToList() ?? new List<EnrichedOrder>();

        var profile = new ProfileResponse
        {
            User = userResponse,
            Orders = enrichedOrders,
            TotalOrders = enrichedOrders.Count,
            TotalSpent = enrichedOrders.Sum(o => o.TotalPrice)
        };

        var cacheOptions = new DistributedCacheEntryOptions
        {
            AbsoluteExpirationRelativeToNow = TimeSpan.FromSeconds(30)
        };

        await _cache.SetStringAsync(cacheKey, JsonSerializer.Serialize(profile), cacheOptions, cancellationToken);

        return profile;
    }
}

public record User(int Id, string Name, string Email, DateTime CreatedAt);
public record Order(int Id, int UserId, int ProductId, int Quantity, decimal TotalPrice, DateTime CreatedAt);
public record Product(int Id, string Name, decimal Price, string Description, int Stock);
public record EnrichedOrder
{
    public int Id { get; init; }
    public int ProductId { get; init; }
    public string ProductName { get; init; } = string.Empty;
    public int Quantity { get; init; }
    public decimal TotalPrice { get; init; }
    public DateTime CreatedAt { get; init; }
}
public record ProfileResponse
{
    public User User { get; init; } = null!;
    public List<EnrichedOrder> Orders { get; init; } = new();
    public int TotalOrders { get; init; }
    public decimal TotalSpent { get; init; }
}

