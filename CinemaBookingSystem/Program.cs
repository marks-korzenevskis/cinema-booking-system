using CinemaBookingSystem.Data;
using CinemaBookingSystem.Models.Entities;
using CinemaBookingSystem.Services;
using Microsoft.AspNetCore.Identity;
using Microsoft.EntityFrameworkCore;
using QuestPDF.Infrastructure;

var builder = WebApplication.CreateBuilder(args);

// Add services to the container.
builder.Services.AddControllersWithViews();

builder.Services.AddDbContext<ApplicationDbContext>(options =>
    options.UseNpgsql(
        builder.Configuration.GetConnectionString("DefaultConnection")
    )
);

builder.Services
    .AddIdentity<ApplicationUser, IdentityRole>()
    .AddEntityFrameworkStores<ApplicationDbContext>()
    .AddDefaultTokenProviders();

builder.Services.AddScoped<
    IUserClaimsPrincipalFactory<ApplicationUser>,
    ApplicationUserClaimsPrincipalFactory>();

builder.Services.AddScoped<SeatHoldService>();
builder.Services.AddScoped<CheckoutService>();
builder.Services.AddScoped<OrderService>();

QuestPDF.Settings.License = LicenseType.Community;

builder.Services.AddScoped<TicketPdfService>();

builder.Services.ConfigureApplicationCookie(options =>
{
    options.LoginPath = "/Account/Login";
    options.AccessDeniedPath = "/Account/AccessDenied";
});

builder.Services.AddHostedService<ScreeningStatusBackgroundService>();
builder.Services.AddHostedService<SeatHoldCleanupBackgroundService>();

builder.Services.Configure<SecurityStampValidatorOptions>(options =>
{
    options.ValidationInterval = TimeSpan.Zero;
});

var app = builder.Build();

using (var scope = app.Services.CreateScope())
{
    var serviceProvider = scope.ServiceProvider;

    // OPTIONAL 1 (Development): apply database migrations automatically on startup,
    // so a fresh clone only needs "dotnet run".
    // Without it, run "dotnet ef database update" before the first start.
    //if (app.Environment.IsDevelopment())
    //{
    //    var dbContext = serviceProvider.GetRequiredService<ApplicationDbContext>();
    //    await dbContext.Database.MigrateAsync();
    //}

    var roleManager = serviceProvider
        .GetRequiredService<RoleManager<IdentityRole>>();

    var userManager = serviceProvider
        .GetRequiredService<UserManager<ApplicationUser>>();

    await DbInitializer.SeedRolesAsync(roleManager);

    await DbInitializer.SeedAdminAsync(
        userManager,
        builder.Configuration);

    // OPTIONAL 2 (Development): create demo data (movies, halls, screenings,
    // demo customers and orders) into an empty database.
    // Demo customers: *@example.com, password "Customer123!" (see README).
    //if (app.Environment.IsDevelopment())
    //{
    //    var context = serviceProvider.GetRequiredService<ApplicationDbContext>();
    //    await DemoDataSeeder.SeedAsync(context, userManager);
    //}
}

// Configure the HTTP request pipeline.
if (!app.Environment.IsDevelopment())
{
    app.UseExceptionHandler("/Home/Error");
    // The default HSTS value is 30 days. You may want to change this for production scenarios, see https://aka.ms/aspnetcore-hsts.
    app.UseHsts();
}

app.UseHttpsRedirection();
app.UseRequestLocalization("en-IE");
app.UseRouting();

app.UseAuthentication();
app.UseAuthorization();

app.MapStaticAssets();

app.MapControllerRoute(
    name: "areas",
    pattern: "{area:exists}/{controller=Dashboard}/{action=Index}/{id?}");

app.MapControllerRoute(
    name: "default",
    pattern: "{controller=Home}/{action=Index}/{id?}")
    .WithStaticAssets();


app.Run();
