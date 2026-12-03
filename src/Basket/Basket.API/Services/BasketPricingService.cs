using BuildingBlocks.Exceptions;
using Discount.Grpc;

namespace Basket.API.Services;

public interface IBasketPricingService
{
    Task PriceBasketAsync(ShoppingCart cart, CancellationToken cancellationToken);
}

public sealed class BasketPricingService(
    ICatalogClient catalogClient,
    DiscountProtoService.DiscountProtoServiceClient discountClient)
    : IBasketPricingService
{
    public async Task PriceBasketAsync(ShoppingCart cart, CancellationToken cancellationToken)
    {
        if (cart.Items.Count == 0)
            return;

        foreach (var item in cart.Items)
        {
            if (item.Quantity <= 0)
                throw new BadRequestException("Basket item quantity must be greater than zero.");

            var product = await catalogClient.GetProductAsync(item.ProductId, cancellationToken);
            if (product is null)
                throw new BadRequestException($"Product '{item.ProductId}' is no longer available.");

            var coupon = await discountClient.GetDiscountAsync(
                new GetDiscountRequest { ProductName = product.Name },
                cancellationToken: cancellationToken);

            item.ProductName = product.Name;
            item.Price = Math.Max(0, product.Price - coupon.Amount);
        }
    }
}
