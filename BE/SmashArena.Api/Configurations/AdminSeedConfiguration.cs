using SmashArena.Common.Constants;
using SmashArena.DataAccess.Entities;
using SmashArena.Repositories.UoW;
using Microsoft.AspNetCore.Identity;
using Microsoft.EntityFrameworkCore;

namespace SmashArena.Api.Configurations
{
    // Creates the first administrator when no Admin exists yet, from Seed:Admin
    // settings (user secrets or environment variables, never a committed hash).
    // Outside Development the account must change its password at first login.
    // Idempotent: does nothing once any Admin exists.
    public static class AdminSeedConfiguration
    {
        public static async Task SeedAdminAsync(this WebApplication app)
        {
            var userName = app.Configuration[ConfigKeys.Seed.AdminUserName];
            var password = app.Configuration[ConfigKeys.Seed.AdminPassword];
            if (string.IsNullOrWhiteSpace(userName) || string.IsNullOrWhiteSpace(password))
            {
                return;
            }

            using var scope = app.Services.CreateScope();
            var unitOfWork = scope.ServiceProvider.GetRequiredService<IUnitOfWork>();
            var userManager = scope.ServiceProvider.GetRequiredService<UserManager<User>>();
            var logger = scope.ServiceProvider.GetRequiredService<ILoggerFactory>().CreateLogger(nameof(AdminSeedConfiguration));

            var userRoles = await unitOfWork.GetRepository<UserRole>().QueryAll();
            if (await userRoles.AnyAsync(ur => ur.RoleId == RolePolicies.Admin.Id))
            {
                return;
            }

            var user = new User
            {
                UserName = userName,
                DisplayName = RolePolicies.Admin.DisplayName,
                EmailConfirmed = true,
                LockoutEnabled = true,
                MustChangePassword = !app.Environment.IsDevelopment(),
            };

            var result = await userManager.CreateAsync(user, password);
            if (!result.Succeeded)
            {
                // Identity's messages describe the policy, never the password itself.
                throw new InvalidOperationException(
                    $"Could not create the first administrator: {string.Join("; ", result.Errors.Select(e => e.Description))}");
            }

            await unitOfWork.GetRepository<UserRole>().Add(new UserRole { UserId = user.Id, RoleId = RolePolicies.Admin.Id });
            await unitOfWork.SaveChanges();

            logger.LogInformation("First administrator {UserName} created", userName);
        }
    }
}
