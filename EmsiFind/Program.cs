using System.Globalization;
using System.Text.Encodings.Web;
using System.Text.Unicode;
using EmsiFind.Data;
using EmsiFind.Infrastructure;
using EmsiFind.Models;
using EmsiFind.Services;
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

// Application services (business rules live here, not in controllers).
builder.Services.AddScoped<IImageStorageService, ImageStorageService>();
builder.Services.AddScoped<ILookupService, LookupService>();
builder.Services.AddScoped<IItemService, ItemService>();
builder.Services.AddScoped<IClaimService, ClaimService>();
builder.Services.AddScoped<IReferenceDataService, ReferenceDataService>();
builder.Services.AddScoped<IAdminItemService, AdminItemService>();
builder.Services.AddScoped<IDashboardService, DashboardService>();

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
        // (all four are our own French pages, see Areas/Identity/Pages/Account)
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

// French page for empty error responses (404, 400...), status code kept. Development too,
// so the 404 page can be checked locally.
app.UseStatusCodePagesWithReExecute("/Home/Status/{0}");

app.UseHttpsRedirection();

// MapStaticAssets (below) only serves files that exist at build time. Photos uploaded at
// runtime into wwwroot/uploads need the classic static file middleware.
app.UseStaticFiles(new StaticFileOptions
{
    OnPrepareResponse = context =>
        context.Context.Response.Headers.XContentTypeOptions = "nosniff"
});

app.UseRequestLocalization();
app.UseRouting();

app.UseAuthentication();
app.UseAuthorization();

app.MapStaticAssets();

// Areas first: /Admin -> Admin/Dashboard/Index.
app.MapControllerRoute(
        name: "areas",
        pattern: "{area:exists}/{controller=Dashboard}/{action=Index}/{id?}")
    .WithStaticAssets();

app.MapControllerRoute(
        name: "default",
        pattern: "{controller=Home}/{action=Index}/{id?}")
    .WithStaticAssets();

app.MapRazorPages()
    .WithStaticAssets();

await DbSeeder.SeedAsync(app.Services);

app.Run();
