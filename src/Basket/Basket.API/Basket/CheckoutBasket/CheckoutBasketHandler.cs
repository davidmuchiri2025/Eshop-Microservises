
using BuildingBlocks.Messaging.Events;
using Basket.API.Services;
using MassTransit;

namespace Basket.API.Basket.CheckoutBasket;

public record CheckoutBasketCommand(BasketCheckoutDto BasketCheckoutDto)
    : ICommand<CheckoutBasketResult>;
public record CheckoutBasketResult(bool IsSuccess, Guid? OrderId);

public class CheckoutBasketCommandValidator
    : AbstractValidator<CheckoutBasketCommand>
{
    public CheckoutBasketCommandValidator()
    {
        RuleFor(x => x.BasketCheckoutDto).NotNull().WithMessage("BasketCheckoutDto can't be null");
        RuleFor(x => x.BasketCheckoutDto.UserName).NotEmpty().WithMessage("UserName is required");
        RuleFor(x => x.BasketCheckoutDto.CustomerId).NotEmpty().WithMessage("CustomerId is required");
        RuleFor(x => x.BasketCheckoutDto.FirstName).NotEmpty().WithMessage("First name is required");
        RuleFor(x => x.BasketCheckoutDto.LastName).NotEmpty().WithMessage("Last name is required");
        RuleFor(x => x.BasketCheckoutDto.EmailAddress).NotEmpty().EmailAddress().WithMessage("A valid email is required");
        RuleFor(x => x.BasketCheckoutDto.PhoneNumber)
            .NotEmpty()
            .Matches(@"^(?:\+?254|0)(?:7|1)\d{8}$")
            .WithMessage("A valid Kenyan mobile number is required");
        RuleFor(x => x.BasketCheckoutDto.AddressLine).NotEmpty().WithMessage("Address is required");
        RuleFor(x => x.BasketCheckoutDto.City).NotEmpty().WithMessage("City/town is required");
        RuleFor(x => x.BasketCheckoutDto.County).NotEmpty().WithMessage("County is required");
        RuleFor(x => x.BasketCheckoutDto.PaymentMethod)
            .InclusiveBetween(1, 3)
            .WithMessage("Payment method must be 1 (M-Pesa), 2 (card) or 3 (PayPal)");
    }
}

public class CheckoutBasketCommandHandler
    (IBasketRepository repository, IBasketPricingService pricingService, IPublishEndpoint publishEndpoint)
    : ICommandHandler<CheckoutBasketCommand, CheckoutBasketResult>
{
    public async Task<CheckoutBasketResult> Handle(CheckoutBasketCommand command, CancellationToken cancellationToken)
    {
        var basket = await repository.GetBasket(command.BasketCheckoutDto.UserName, cancellationToken);
        if (basket == null || basket.Items.Count == 0)
        {
            return new CheckoutBasketResult(false, null);
        }

        // Re-price at checkout so a stale or client-modified basket cannot change the amount charged.
        await pricingService.PriceBasketAsync(basket, cancellationToken);

        var eventMessage = command.BasketCheckoutDto.Adapt<BasketCheckoutEvent>();
        eventMessage.OrderId = Guid.NewGuid();
        eventMessage.TotalPrice = basket.TotalPrice;
        eventMessage.Currency = "KES";
        eventMessage.Items = basket.Items
            .Select(item => new BasketCheckoutItem(
                item.ProductId,
                item.ProductName,
                item.Quantity,
                item.Price))
            .ToList();

        await publishEndpoint.Publish(eventMessage, cancellationToken);

        await repository.DeleteBasket(command.BasketCheckoutDto.UserName, cancellationToken);

        return new CheckoutBasketResult(true, eventMessage.OrderId);
    }
}
