namespace Basket.API.Dtos;

public class BasketCheckoutDto
{
    public string UserName { get; set; } = default!;
    public Guid CustomerId { get; set; } = default!;

    // Shipping address
    public string FirstName { get; set; } = default!;
    public string LastName { get; set; } = default!;
    public string EmailAddress { get; set; } = default!;
    public string PhoneNumber { get; set; } = default!;
    public string AddressLine { get; set; } = default!;
    public string City { get; set; } = default!;
    public string County { get; set; } = default!;
    public string Country { get; set; } = "Kenya";
    public string? PostalCode { get; set; }

    // Payment selection only. Card details are collected by the payment provider.
    public int PaymentMethod { get; set; }
}
