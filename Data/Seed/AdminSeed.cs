using Microsoft.AspNetCore.Identity;
using Microsoft.EntityFrameworkCore;
using PlasticFactoryManagement.Models;

namespace PlasticFactoryManagement.Data.Seeding;

/// <summary>Runs on every startup: applies migrations, ensures roles and the default admin account exist.</summary>
public static class AdminSeed
{
    public const string AdminEmail = "Adam@plast.com";
    private const string AdminPassword = "Adam@@##2027";

    public static async Task Run(IServiceProvider provider)
    {
        using var scope = provider.CreateScope();
        var sp = scope.ServiceProvider;
        await sp.GetRequiredService<ApplicationDbContext>().Database.MigrateAsync();

        var roles = sp.GetRequiredService<RoleManager<IdentityRole>>();
        foreach (var r in new[] { "Admin", "Owner", "Employee" })
            if (!await roles.RoleExistsAsync(r))
                await roles.CreateAsync(new IdentityRole(r));

        var users = sp.GetRequiredService<UserManager<ApplicationUser>>();
        var user = await users.FindByEmailAsync(AdminEmail) ?? await users.FindByNameAsync(AdminEmail);
        if (user == null)
        {
            user = new ApplicationUser { UserName = AdminEmail, Email = AdminEmail, EmailConfirmed = true };
            var result = await users.CreateAsync(user, AdminPassword);
            if (!result.Succeeded)
                throw new InvalidOperationException(string.Join(",", result.Errors.Select(x => x.Description)));
        }
        if (!await users.IsInRoleAsync(user, "Admin"))
            await users.AddToRoleAsync(user, "Admin");
    }
}
