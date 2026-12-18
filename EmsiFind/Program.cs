using System.Globalization;
using System.Text.Encodings.Web;
using System.Text.Unicode;
using EmsiFind.Data;
using EmsiFind.Infrastructure;
using EmsiFind.Models;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Localization;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.WebEncoders;

var builder = WebApplication.CreateBuilder(args);

// Database
var connectionString = builder.Configuration.GetConnectionString("DefaultConnection")
    ?? throw new InvalidOperationException("Connection string 'DefaultConnection' not found.");
builder.Services.AddDbContext<ApplicationDbContext>(options => options.UseSqlServer(connectionString));
builder.Services.AddDatabaseDeveloperPageExceptionFilter();

// Identity with roles (Student, Admin). No email sending in this project.
builder.Services
    .AddDefaultIdentity<ApplicationUser>(options =>
    {
        options.SignIn.RequireConfirmedAccount = false;

        options.Password.RequiredLength = 8;
        options.Password.RequireDigit = true;
        options.Password.RequireUppercase = true;
        options.Password.RequireLowercase = true;
        options.Password.RequireNonAlphanumeric = false;

        options.Lockout.MaxFailedAccessAttempts = 5;
        options.Lockout.DefaultLockoutTimeSpan = TimeSpan.FromMinutes(15);
        options.Lockout.AllowedForNewUsers = true;

        options.User.RequireUniqueEmail = true;
    })
    .AddRoles<IdentityRole>()
    .AddClaimsPrincipalFactory<AppClaimsPrincipalFactory>()
    .AddErrorDescriber<FrenchIdentityErrorDescriber>()
    .AddEntityFrameworkStores<ApplicationDbContext>();

builder.Services.ConfigureApplicationCookie(options =>
{
    options.LoginPath = "/Identity/Account/Login";
    options.AccessDeniedPath = "/Identity/Account/AccessDenied";
});

builder.Services.AddControllersWithViews();
builder.Services.AddRazorPages(options =>
{
    // Only Register, Login, AccessDenied (and Logout, used by the navbar) are kept.
    // Every other default Identity UI page (Manage, ForgotPassword, ...) is in English
    // or depends on email sending: its route is removed, so it answers 404.
    options.Conventions.AddAreaFolderRouteModelConvention("Identity", "/Account", model =>
    {
        var page = model.ViewEnginePath;
        string[] allowed = ["/Account/Register", "/Account/Login", "/Account/AccessDenied", "/Account/Logout"];
        if (!allowed.Contains(page, StringComparer.OrdinalIgnoreCase))
        {
            foreach (var selector in model.Selectors.ToList())
            {
                model.Selectors.Remove(selector);
            }
        }
    });
});

// French is the only culture (dates dd/MM/yyyy).
var french = new CultureInfo("fr-FR");
builder.Services.Configure<RequestLocalizationOptions>(options =>
{
    options.DefaultRequestCulture = new RequestCulture(french);
    options.SupportedCultures = [french];
    options.SupportedUICultures = [french];
    options.RequestCultureProviders.Clear();
});

// Output accented letters as-is (é, not &#xE9;). HTML special characters are still encoded.
builder.Services.Configure<WebEncoderOptions>(options =>
    options.TextEncoderSettings = new TextEncoderSettings(UnicodeRanges.All));

var app = builder.Build();

if (app.Environment.IsDevelopment())
{
    app.UseMigrationsEndPoint();
}
else
{
    app.UseExceptionHandler("/Home/Error");
    app.UseHsts();
}

app.UseHttpsRedirection();
app.UseRequestLocalization();
app.UseRouting();

app.UseAuthentication();
app.UseAuthorization();

app.MapStaticAssets();

app.MapControllerRoute(
        name: "default",
        pattern: "{controller=Home}/{action=Index}/{id?}")
    .WithStaticAssets();

app.MapRazorPages()
    .WithStaticAssets();

await DbSeeder.SeedAsync(app.Services);

app.Run();
