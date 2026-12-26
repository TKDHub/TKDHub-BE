using Identity.Application.Contracts;
using Identity.Domain.Entities;
using Identity.Infrastructure.Persistence;
using Microsoft.EntityFrameworkCore;
using Shared.Domain.Enums;

namespace Identity.API.Extensions;

/// <summary>
/// Creates the platform Root account from configuration, because nothing above it can create one.
/// Set <c>RootUser:Username</c>, <c>RootUser:Email</c> and <c>RootUser:Password</c> (use environment
/// variables on a server). It only runs when all three are present and no user with that username exists;
/// the account lives in a tenant named "Platform".
/// </summary>
public static class RootUserSeeder
{
    public static IApplicationBuilder SeedRootUser(this IApplicationBuilder app)
    {
        using var scope = app.ApplicationServices.CreateScope();
        var sp = scope.ServiceProvider;
        var config = sp.GetRequiredService<IConfiguration>().GetSection("RootUser");
        var logger = sp.GetRequiredService<ILoggerFactory>().CreateLogger("RootUserSeeder");

        var username = config["Username"]?.Trim();
        var email = config["Email"]?.Trim().ToLowerInvariant();
        var password = config["Password"];
        if (string.IsNullOrWhiteSpace(username) || string.IsNullOrWhiteSpace(email) || string.IsNullOrEmpty(password))
            return app;

        var db = sp.GetRequiredService<IdentityDbContext>();

        if (db.Users.IgnoreQueryFilters().Any(u => u.Username == username))
        {
            logger.LogInformation("Root user '{Username}' already exists — nothing to seed", username);
            return app;
        }

        var tenant = db.Tenants.FirstOrDefault(t => t.Subdomain == "platform");
        if (tenant is null)
        {
            tenant = new Tenant
            {
                Id = Guid.NewGuid(), Name = "Platform", Subdomain = "platform", ContactEmail = email,
                SubscriptionPlan = "Platform", MaxUsers = 1000, CreatedOn = DateTimeOffset.UtcNow,
                CreatedByEmail = email, CreatedByName = "System", StatusId = (short)EntityStatusEnum.Active,
            };
            db.Tenants.Add(tenant);
        }

        var user = new User
        {
            Id = Guid.NewGuid(), TenantId = tenant.Id, Username = username, Email = email,
            PasswordHash = sp.GetRequiredService<IPasswordHasher>().HashPassword(password),
            EmailConfirmed = true, CreatedOn = DateTimeOffset.UtcNow, CreatedByEmail = email, CreatedByName = "System",
            StatusId = (short)EntityStatusEnum.Active,
        };
        user.UserRoles.Add(new UserRole { UserId = user.Id, RoleId = UserRoleEnum.Root });
        db.Users.Add(user);
        db.SaveChanges();

        logger.LogWarning("Root user '{Username}' created in tenant 'Platform'", username);
        return app;
    }
}
