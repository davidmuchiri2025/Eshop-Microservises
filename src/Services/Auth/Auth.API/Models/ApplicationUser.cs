namespace Auth.API.Models;

public sealed class ApplicationUser : IdentityUser<Guid>
{
    public string DisplayName { get; set; } = default!;

    // Used by Basket and Ordering. Defaults to the Identity user id.
    public Guid CustomerId { get; set; }
}
