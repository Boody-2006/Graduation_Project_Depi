using Microsoft.AspNetCore.Hosting;
using Microsoft.AspNetCore.Identity;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.Hosting;
using Microsoft.Extensions.Logging;
using MediCare.Data.Data;
using MediCare.Data.Entities;

namespace MediCare.Web.Data
{
    public static class DbInitializer
    {
        public static async Task SeedRolesAndAdminAsync(IServiceProvider serviceProvider)
        {
            var roleManager = serviceProvider.GetRequiredService<RoleManager<IdentityRole>>();
            var userManager = serviceProvider.GetRequiredService<UserManager<ApplicationUser>>();
            var dbContext = serviceProvider.GetRequiredService<ApplicationDbContext>();
            var configuration = serviceProvider.GetRequiredService<IConfiguration>();
            var environment = serviceProvider.GetService<IWebHostEnvironment>();
            var logger = serviceProvider.GetService<ILoggerFactory>()?.CreateLogger("DbInitializer");

            // 1. Apply any pending EF Core Migrations
            await dbContext.Database.MigrateAsync();

            // 2. Seed Roles: Admin, Doctor, Patient
            string[] roles = { "Admin", "Doctor", "Patient" };
            foreach (var role in roles)
            {
                if (!await roleManager.RoleExistsAsync(role))
                {
                    await roleManager.CreateAsync(new IdentityRole(role));
                }
            }

            // 3. Seed Default Admin Account (Admin represents Assistant in the ERD)
            const string adminEmail = "admin@medicare.com";
            var adminPassword = configuration["Seed:AdminPassword"];

            if (string.IsNullOrWhiteSpace(adminPassword))
            {
                logger?.LogWarning("Admin account seeding skipped: 'Seed:AdminPassword' configuration is missing or empty. To seed the default administrator account, configure 'Seed:AdminPassword' via User Secrets or Environment Variables.");
                return;
            }

            var adminUser = await userManager.FindByEmailAsync(adminEmail);
            if (adminUser == null)
            {
                adminUser = new ApplicationUser
                {
                    UserName = adminEmail,
                    Email = adminEmail,
                    EmailConfirmed = true,
                    FirstName = "Clinic",
                    LastName = "Admin",
                    CreatedAt = DateTime.UtcNow
                };

                var createResult = await userManager.CreateAsync(adminUser, adminPassword);
                if (createResult.Succeeded)
                {
                    await userManager.AddToRoleAsync(adminUser, "Admin");

                    // Link Admin to Assistant entity per ERD requirements
                    var assistantExists = await dbContext.Assistants.AnyAsync(a => a.Id == adminUser.Id);
                    if (!assistantExists)
                    {
                        dbContext.Assistants.Add(new Assistant { Id = adminUser.Id });
                        await dbContext.SaveChangesAsync();
                    }
                }
            }
            else
            {
                // Sync password: if the stored hash no longer matches the configured secret,
                // reset it so the seeder always stays in sync with User Secrets / env vars.
                if (!await userManager.CheckPasswordAsync(adminUser, adminPassword))
                {
                    var token = await userManager.GeneratePasswordResetTokenAsync(adminUser);
                    var resetResult = await userManager.ResetPasswordAsync(adminUser, token, adminPassword);
                    if (resetResult.Succeeded)
                    {
                        logger?.LogInformation("Admin password successfully synced with 'Seed:AdminPassword'.");
                    }
                    else
                    {
                        var errors = string.Join(", ", resetResult.Errors.Select(e => e.Description));
                        logger?.LogError("Failed to sync admin password with 'Seed:AdminPassword': {Errors}", errors);
                    }
                }

                // Unlock account if locked out (strictly restricted to Development environment to preserve security in staging/production)
                if (await userManager.IsLockedOutAsync(adminUser))
                {
                    if (environment?.IsDevelopment() == true)
                    {
                        await userManager.SetLockoutEndDateAsync(adminUser, DateTimeOffset.UtcNow);
                        logger?.LogWarning("Admin account was locked out — lockout lifted automatically on startup (Development environment only).");
                    }
                    else
                    {
                        logger?.LogWarning("Admin account is currently locked out. Lockout was NOT lifted automatically because the application is running outside the Development environment.");
                    }
                }

                // Ensure Admin role
                if (!await userManager.IsInRoleAsync(adminUser, "Admin"))
                {
                    await userManager.AddToRoleAsync(adminUser, "Admin");
                }

                // Ensure Assistant record exists
                var assistantExists = await dbContext.Assistants.AnyAsync(a => a.Id == adminUser.Id);
                if (!assistantExists)
                {
                    dbContext.Assistants.Add(new Assistant { Id = adminUser.Id });
                    await dbContext.SaveChangesAsync();
                }
            }
        }
    }
}
