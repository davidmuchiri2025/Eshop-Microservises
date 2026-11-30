using Auth.API.Data;

namespace Auth.API.Extensions;

public static class DatabaseExtensions
{
    public static async Task<WebApplication> InitialiseDatabaseAsync(this WebApplication app)
    {
        await using var scope = app.Services.CreateAsyncScope();

        var dbContext = scope.ServiceProvider.GetRequiredService<AuthDbContext>();
        await dbContext.Database.EnsureCreatedAsync();

        var roleManager = scope.ServiceProvider.GetRequiredService<RoleManager<ApplicationRole>>();
        await EnsureRoleAsync(roleManager, AuthRoles.Customer);
        await EnsureRoleAsync(roleManager, AuthRoles.Admin);

        var userManager = scope.ServiceProvider.GetRequiredService<UserManager<ApplicationUser>>();
        await EnsureAdminAsync(app, userManager);

        return app;
    }

    private static async Task EnsureRoleAsync(
        RoleManager<ApplicationRole> roleManager,
        string roleName)
    {
        if (await roleManager.RoleExistsAsync(roleName))
            return;

        var result = await roleManager.CreateAsync(new ApplicationRole { Name = roleName });
        if (!result.Succeeded)
            throw new InvalidOperationException($"Could not create role '{roleName}': {FormatErrors(result)}");
    }

    private static async Task EnsureAdminAsync(
        WebApplication app,
        UserManager<ApplicationUser> userManager)
    {
        var email = app.Configuration["AuthSeed:Admin:Email"];
        var password = app.Configuration["AuthSeed:Admin:Password"];

        if (string.IsNullOrWhiteSpace(email) || string.IsNullOrWhiteSpace(password))
        {
            if (!app.Environment.IsDevelopment())
                throw new InvalidOperationException("AuthSeed:Admin:Email and AuthSeed:Admin:Password must be configured outside Development.");

            email = "admin@eshop.local";
            password = "Admin@12345";
        }

        var admin = await userManager.FindByEmailAsync(email);
        if (admin is null)
        {
            admin = new ApplicationUser
            {
                Id = Guid.NewGuid(),
                UserName = email,
                Email = email,
                EmailConfirmed = true,
                DisplayName = "Administrator"
            };
            admin.CustomerId = admin.Id;

            var created = await userManager.CreateAsync(admin, password);
            if (!created.Succeeded)
                throw new InvalidOperationException($"Could not seed admin user: {FormatErrors(created)}");
        }

        if (!await userManager.IsInRoleAsync(admin, AuthRoles.Admin))
        {
            var added = await userManager.AddToRoleAsync(admin, AuthRoles.Admin);
            if (!added.Succeeded)
                throw new InvalidOperationException($"Could not assign admin role: {FormatErrors(added)}");
        }
    }

    private static string FormatErrors(IdentityResult result) =>
        string.Join("; ", result.Errors.Select(error => error.Description));
}
