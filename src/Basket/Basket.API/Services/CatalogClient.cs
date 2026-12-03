using System.Net;
using System.Net.Http.Json;

namespace Basket.API.Services;

public sealed record CatalogProduct(Guid Id, string Name, decimal Price);

public interface ICatalogClient
{
    Task<CatalogProduct?> GetProductAsync(Guid productId, CancellationToken cancellationToken);
}

public sealed class CatalogClient(HttpClient httpClient) : ICatalogClient
{
    public async Task<CatalogProduct?> GetProductAsync(Guid productId, CancellationToken cancellationToken)
    {
        using var response = await httpClient.GetAsync($"/products/{productId}", cancellationToken);

        if (response.StatusCode == HttpStatusCode.NotFound)
            return null;

        response.EnsureSuccessStatusCode();

        var payload = await response.Content.ReadFromJsonAsync<GetProductByIdResponse>(cancellationToken);

        return payload?.Product is null
            ? null
            : new CatalogProduct(payload.Product.Id, payload.Product.Name, payload.Product.Price);
    }

    private sealed record GetProductByIdResponse(ProductPayload Product);

    private sealed record ProductPayload(Guid Id, string Name, decimal Price);
}
