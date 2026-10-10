using Microsoft.AspNetCore.Identity;
using Microsoft.EntityFrameworkCore;
using PlasticFactoryManagement.Models;

namespace PlasticFactoryManagement.Data.Seeding;
using PlasticFactoryManagement.Data;

public static class UserSetup
{
    public static async Task Create(IServiceProvider provider, IConfiguration config)
    {
        using var scope = provider.CreateScope();
        var db = scope.ServiceProvider.GetRequiredService<ApplicationDbContext>();
        await db.Database.MigrateAsync();
        var email = config["UserEmail"];
        var password = config["UserPassword"];
        var role = config["UserRole"] ?? "Employee";
        if (string.IsNullOrWhiteSpace(email) || string.IsNullOrWhiteSpace(password) || !new[]
        {
            "Admin",
            "Owner",
            "Employee"
        }.Contains(role))
            throw new InvalidOperationException("Set UserEmail, UserPassword and UserRole (Admin, Owner, Employee) using environment variables.");
        var roles = scope.ServiceProvider.GetRequiredService<RoleManager<IdentityRole>>();
        foreach (var r in new[]
        {
            "Admin",
            "Owner",
            "Employee"
        }

        )
            if (!await roles.RoleExistsAsync(r))
            {
                var created = await roles.CreateAsync(new IdentityRole(r));
                if (!created.Succeeded)
                    throw new InvalidOperationException("Role creation failed");
            }

        var users = scope.ServiceProvider.GetRequiredService<UserManager<ApplicationUser>>();
        if (await users.FindByEmailAsync(email) != null)
            throw new InvalidOperationException("User already exists; no change was made.");
        var user = new ApplicationUser
        {
            UserName = email,
            Email = email,
            EmailConfirmed = true
        };
        var result = await users.CreateAsync(user, password);
        if (!result.Succeeded)
            throw new InvalidOperationException(string.Join("; ", result.Errors.Select(x => x.Description)));
        var assigned = await users.AddToRoleAsync(user, role);
        if (!assigned.Succeeded)
            throw new InvalidOperationException("User created but role assignment failed");
        Console.WriteLine("User created successfully.");
    }
}
