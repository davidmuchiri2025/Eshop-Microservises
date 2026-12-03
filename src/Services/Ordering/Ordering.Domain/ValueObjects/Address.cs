namespace Ordering.Domain.ValueObjects;

public record Address(
    string FirstName,
    string LastName,
    string? EmailAddress,
    string PhoneNumber,
    string AddressLine,
    string City,
    string County,
    string Country,
    string? PostalCode)
{
    public static Address Of(
        string firstName,
        string lastName,
        string? emailAddress,
        string phoneNumber,
        string addressLine,
        string city,
        string county,
        string country,
        string? postalCode) =>
        new(firstName, lastName, emailAddress, phoneNumber, addressLine, city, county, country, postalCode);
}
