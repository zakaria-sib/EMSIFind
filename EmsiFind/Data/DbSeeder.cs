using EmsiFind.Models;
using Microsoft.AspNetCore.Identity;
using Microsoft.EntityFrameworkCore;

namespace EmsiFind.Data;

/// <summary>
/// Runs at startup: applies pending migrations, then seeds roles, the admin account,
/// categories and locations. Idempotent: running it twice creates no duplicates.
/// </summary>
public static class DbSeeder
{
    public static readonly string[] CategoryNames =
    [
        "Électronique",
        "Clés",
        "Cartes et badges",
        "Vêtements",
        "Sacs",
        "Livres et cahiers",
        "Autre"
    ];

    public static readonly string[] LocationNames =
    [
        "Bibliothèque",
        "Cafétéria",
        "Amphithéâtre",
        "Salles de cours",
        "Laboratoires",
        "Parking",
        "Cour",
        "Autre"
    ];

    public static async Task SeedAsync(IServiceProvider services)
    {
        using var scope = services.CreateScope();
        var provider = scope.ServiceProvider;
        var logger = provider.GetRequiredService<ILoggerFactory>().CreateLogger(typeof(DbSeeder));
        var db = provider.GetRequiredService<ApplicationDbContext>();

        // Creates the database on a fresh machine and applies every pending migration.
        await db.Database.MigrateAsync();

        await SeedRolesAsync(provider.GetRequiredService<RoleManager<IdentityRole>>());
        await SeedAdminAsync(
            provider.GetRequiredService<UserManager<ApplicationUser>>(),
            provider.GetRequiredService<IConfiguration>(),
            logger);
        await SeedCategoriesAsync(db);
        await SeedLocationsAsync(db);

        // Demo accounts, items and claims: Development only, created once.
        if (provider.GetRequiredService<IHostEnvironment>().IsDevelopment())
        {
            await DemoDataSeeder.SeedAsync(provider, logger);
        }
    }

    private static async Task SeedRolesAsync(RoleManager<IdentityRole> roleManager)
    {
        foreach (var role in new[] { AppRoles.Student, AppRoles.Admin })
        {
            if (!await roleManager.RoleExistsAsync(role))
            {
                await roleManager.CreateAsync(new IdentityRole(role));
            }
        }
    }

    private static async Task SeedAdminAsync(
        UserManager<ApplicationUser> userManager, IConfiguration config, ILogger logger)
    {
        var email = config["Seed:AdminEmail"];
        var password = config["Seed:AdminPassword"];
        if (string.IsNullOrWhiteSpace(email) || string.IsNullOrWhiteSpace(password))
        {
            logger.LogWarning(
                "Admin account not seeded: set Seed:AdminEmail and Seed:AdminPassword with dotnet user-secrets.");
            return;
        }

        var admin = await userManager.FindByEmailAsync(email);
        if (admin is null)
        {
            admin = new ApplicationUser
            {
                UserName = email,
                Email = email,
                EmailConfirmed = true,
                FullName = "Administrateur"
            };
            var result = await userManager.CreateAsync(admin, password);
            if (!result.Succeeded)
            {
                // Typically: Seed:AdminPassword does not meet the password rules.
                logger.LogError("Admin account {Email} NOT created: {Errors}", email, Describe(result));
                return;
            }
            logger.LogInformation("Admin account {Email} created.", email);
        }

        if (!await userManager.IsInRoleAsync(admin, AppRoles.Admin))
        {
            var result = await userManager.AddToRoleAsync(admin, AppRoles.Admin);
            if (!result.Succeeded)
            {
                logger.LogError("Admin role NOT given to {Email}: {Errors}", email, Describe(result));
            }
        }
    }

    private static string Describe(IdentityResult result) =>
        string.Join(" | ", result.Errors.Select(e => $"{e.Code}: {e.Description}"));

    // Categories and locations are seeded only into an empty table, so that a category the
    // admin later renames or deletes is not re-created at the next startup.
    private static async Task SeedCategoriesAsync(ApplicationDbContext db)
    {
        if (await db.Categories.AnyAsync())
        {
            return;
        }
        db.Categories.AddRange(CategoryNames.Select(name => new Category { Name = name }));
        await db.SaveChangesAsync();
    }

    private static async Task SeedLocationsAsync(ApplicationDbContext db)
    {
        if (await db.Locations.AnyAsync())
        {
            return;
        }
        db.Locations.AddRange(LocationNames.Select(name => new Location { Name = name }));
        await db.SaveChangesAsync();
    }
}
