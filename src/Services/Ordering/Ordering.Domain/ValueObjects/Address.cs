namespace Ordering.Domain.ValueObjects;

public record Address(
    string FirstName,
    string LastName,
    string? EmailAddress,
    string AddressLine,
    string Country,
    string State,
    string ZipCode)
{
    public static Address Of(
        string firstName,
        string lastName,
        string? emailAddress,
        string addressLine,
        string country,
        string state,
        string zipCode) =>
        new(firstName, lastName, emailAddress, addressLine, country, state, zipCode);
}
