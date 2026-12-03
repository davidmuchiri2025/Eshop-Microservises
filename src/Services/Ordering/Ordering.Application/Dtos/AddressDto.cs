namespace Ordering.Application.Dtos;

public record AddressDto(
    string FirstName,
    string LastName,
    string? EmailAddress,
    string PhoneNumber,
    string AddressLine,
    string City,
    string County,
    string Country,
    string? PostalCode);
