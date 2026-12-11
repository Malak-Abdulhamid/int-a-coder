using LearningPlatform.Data;
using LearningPlatform.Filters;
using LearningPlatform.Services;
using LearningPlatform.Services.Interfaces;
using Microsoft.AspNetCore.Identity;
using Microsoft.EntityFrameworkCore;

if (args.Length > 0 && args[0] == "--make-admin-hash")
{
    var hasher = new PasswordHasher<IdentityUser>();

    Console.Write("Enter Admin 1 password: ");
    var password1 = Console.ReadLine();

    Console.Write("Enter Admin 2 password: ");
    var password2 = Console.ReadLine();

    Console.WriteLine("ADMIN1 HASH:");
    Console.WriteLine(hasher.HashPassword(new IdentityUser(), password1!));

    Console.WriteLine("ADMIN2 HASH:");
    Console.WriteLine(hasher.HashPassword(new IdentityUser(), password2!));

    return;
}

var builder = WebApplication.CreateBuilder(args);

// Add EF Core + SQL Server
var connectionString = builder.Configuration.GetConnectionString("DefaultConnection")
    ?? throw new InvalidOperationException("Connection string 'DefaultConnection' not found.");

builder.Services.AddDbContext<ApplicationDbContext>(options =>
    options.UseSqlServer(connectionString));

// Add ASP.NET Core Identity
builder.Services.AddIdentity<IdentityUser, IdentityRole>(options =>
    {
        options.Password.RequiredLength = 8;
        options.Password.RequireDigit = true;
        options.Password.RequireLowercase = true;
        options.Password.RequireUppercase = true;
        options.Password.RequireNonAlphanumeric = false;
        options.User.RequireUniqueEmail = true;
    })
    .AddEntityFrameworkStores<ApplicationDbContext>()
    .AddDefaultTokenProviders();

builder.Services.ConfigureApplicationCookie(options =>
{
    options.LoginPath = "/Account/Login";
    options.AccessDeniedPath = "/Error/AccessDenied";
});

// Application services (Controllers -> Services -> DbContext)
builder.Services.AddScoped<IAccountService, AccountService>();
builder.Services.AddScoped<IPublicCourseService, PublicCourseService>();
builder.Services.AddScoped<IPublicTeacherService, PublicTeacherService>();
builder.Services.AddScoped<ILayoutDataService, LayoutDataService>();
builder.Services.AddScoped<IStudentCourseService, StudentCourseService>();
builder.Services.AddScoped<IStudentLearningService, StudentLearningService>();
builder.Services.AddScoped<IStudentAssessmentService, StudentAssessmentService>();
builder.Services.AddScoped<IStudentActivityService, StudentActivityService>();
builder.Services.AddScoped<ITeacherCourseService, TeacherCourseService>();
builder.Services.AddScoped<ITeacherContentService, TeacherContentService>();
builder.Services.AddScoped<ITeacherGradingService, TeacherGradingService>();
builder.Services.AddScoped<ITeacherAnalyticsAndAccountService, TeacherAnalyticsAndAccountService>();
builder.Services.AddScoped<IGuardianService, GuardianService>();
builder.Services.AddScoped<IAdminCourseService, AdminCourseService>();
builder.Services.AddScoped<IAdminModerationService, AdminModerationService>();
builder.Services.AddScoped<IAdminFinanceAndSystemService, AdminFinanceAndSystemService>();
builder.Services.AddScoped<DashboardLayoutDataFilter>();

builder.Services.AddControllersWithViews(options =>
{
    options.Filters.AddService<DashboardLayoutDataFilter>();
});

var app = builder.Build();


if (builder.Configuration.GetValue<bool>("SeedData:Enabled"))
{
    app.Logger.LogWarning("ADMIN SEEDING STARTED");

    try
    {
        using var scope = app.Services.CreateScope();

        await DbInitializer.SeedAsync(
            scope.ServiceProvider,
            builder.Configuration
        );

        app.Logger.LogInformation(
            "ADMIN SEEDING COMPLETED SUCCESSFULLY"
        );
    }
    catch (Exception ex)
    {
        app.Logger.LogError(
            ex,
            "ADMIN SEEDING FAILED"
        );
    }
}


// Configure the HTTP request pipeline.
if (!app.Environment.IsDevelopment())
{
    app.UseExceptionHandler("/Error/ServerError");
    // The default HSTS value is 30 days. You may want to change this for production scenarios, see https://aka.ms/aspnetcore-hsts.
    app.UseHsts();
}

// Maps 403 / 404 / 500 status codes to the Codex error pages.
app.UseStatusCodePagesWithReExecute("/Error/Status/{0}");

app.UseHttpsRedirection();
app.UseRouting();

app.UseAuthentication();
app.UseAuthorization();

app.MapStaticAssets();

app.MapControllerRoute(
        name: "areas",
        pattern: "{area:exists}/{controller=Dashboard}/{action=Index}/{id?}")
    .WithStaticAssets();

app.MapControllerRoute(
        name: "default",
        pattern: "{controller=Home}/{action=Index}/{id?}")
    .WithStaticAssets();

app.Run();
