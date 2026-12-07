using MediCare.Data.UnitOfWork;
using MediCare.Data.Data;
using MediCare.Data.Entities;
using MediCare.Services.Factories;
using MediCare.Services.Implementations;
using MediCare.Services.Interfaces;
using MediCare.Web.Data;
using MediCare.Web.Hubs;
using MediCare.Web.Services;
using Microsoft.AspNetCore.Identity;
using Microsoft.EntityFrameworkCore;
using QuestPDF.Infrastructure;
using MediCare.Data.Repositories.Implementations;
using MediCare.Data.Repositories.Interfaces;

QuestPDF.Settings.License = LicenseType.Community;

var builder = WebApplication.CreateBuilder(args);

// Add services to the container.
var connectionString = builder.Configuration.GetConnectionString("DefaultConnection")
    ?? throw new InvalidOperationException(
        "Connection string 'DefaultConnection' not found.");

builder.Services.AddDbContext<ApplicationDbContext>(options =>
    options.UseSqlServer(connectionString, sqlServerOptions =>
        sqlServerOptions.EnableRetryOnFailure(
            maxRetryCount: 2,
            maxRetryDelay: TimeSpan.FromSeconds(2),
            errorNumbersToAdd: new[] { -2 })));

// Generic Repository
builder.Services.AddScoped(typeof(IGenericRepository<>),typeof(GenericRepository<>));

// Specific Repositories
builder.Services.AddScoped<IDoctorRepository, DoctorRepository>();
builder.Services.AddScoped<IPatientRepository, PatientRepository>();
builder.Services.AddScoped<IAppointmentRepository, AppointmentRepository>();
builder.Services.AddScoped<ISpecializationRepository, SpecializationRepository>();
builder.Services.AddScoped<IMedicalRecordRepository, MedicalRecordRepository>();
builder.Services.AddScoped<IPrescriptionRepository, PrescriptionRepository>();
builder.Services.AddScoped<INotificationRepository, NotificationRepository>();

// Unit Of Work
builder.Services.AddScoped<IUnitOfWork,UnitOfWork>();

builder.Services.AddIdentity<ApplicationUser, IdentityRole>(options =>
{
    options.SignIn.RequireConfirmedAccount = false;
    options.Password.RequireDigit = true;
    options.Password.RequireLowercase = false;
    options.Password.RequireUppercase = false;
    options.Password.RequireNonAlphanumeric = false;
    options.Password.RequiredLength = 6;
    options.User.RequireUniqueEmail = true;

    // Lockout settings against brute-force attacks.
    options.Lockout.DefaultLockoutTimeSpan = TimeSpan.FromMinutes(15);
    options.Lockout.MaxFailedAccessAttempts = 5;
    options.Lockout.AllowedForNewUsers = true;
})
.AddEntityFrameworkStores<ApplicationDbContext>()
.AddDefaultTokenProviders();

builder.Services.ConfigureApplicationCookie(options =>
{
    options.Cookie.Name = ".MediCare.Auth";
    options.LoginPath = "/Account/Login";
    options.LogoutPath = "/Account/Logout";
    options.AccessDeniedPath = "/Account/AccessDenied";
    options.Cookie.HttpOnly = true;
    options.Cookie.SameSite = SameSiteMode.Lax;
    options.Cookie.SecurePolicy = builder.Environment.IsDevelopment()
        ? CookieSecurePolicy.SameAsRequest
        : CookieSecurePolicy.Always;
    options.ExpireTimeSpan = TimeSpan.FromDays(7);
    options.SlidingExpiration = true;
});

builder.Services.Configure<SecurityStampValidatorOptions>(options =>
{
    // Re-validate security stamps frequently so blocked/deactivated users are signed out promptly.
    options.ValidationInterval = TimeSpan.FromMinutes(1);
});

// Register authentication and application services.
builder.Services.AddHttpContextAccessor();
builder.Services.AddScoped<IAuthService, AuthService>();
builder.Services.AddScoped<IDoctorService, DoctorService>();
builder.Services.AddScoped<IDoctorDashboardService, DoctorDashboardService>();
builder.Services.AddScoped<ICurrentUserService, CurrentUserService>();
builder.Services.AddScoped<IAdminDashboardService, AdminDashboardService>();
builder.Services.AddScoped<IAdminDoctorService, AdminDoctorService>();
builder.Services.AddScoped<IReportsService, ReportsService>();
builder.Services.AddScoped<IAdminPatientService, AdminPatientService>();
builder.Services.AddScoped<IAdminSpecializationService, AdminSpecializationService>();
builder.Services.AddScoped<IClinicSettingsService, ClinicSettingsService>();
builder.Services.AddScoped<IBookingService, BookingService>();

// Patient Profile (Week 4 - Person 2).
builder.Services.AddScoped<IPatientProfileService, PatientProfileService>();
builder.Services.AddScoped<IDoctorReviewService, DoctorReviewService>();
builder.Services.AddScoped<INotificationPreferenceService, NotificationPreferenceService>();
builder.Services.AddScoped<IPatientMedicalDocumentsService, PatientMedicalDocumentsService>();

// Medical records, prescriptions, and MRI repositories/services.
builder.Services.AddScoped<IMedicalRecordRepository, MedicalRecordRepository>();
builder.Services.AddScoped<IPrescriptionRepository, PrescriptionRepository>();
builder.Services.AddScoped<IMedicalRecordService, MedicalRecordService>();
builder.Services.AddScoped<IPrescriptionService, PrescriptionService>();
builder.Services.AddScoped<IMedicalDocumentService, MedicalDocumentService>();
builder.Services.AddScoped<IReportExportService, ReportExportService>();
builder.Services.AddScoped<IMriScanRepository, MriScanRepository>();

// Appointment Engine (Person 4).
builder.Services.AddScoped<IAppointmentFactory, AppointmentFactory>();
builder.Services.AddScoped<IAppointmentService, AppointmentService>();

// MRI feature (Person 6). Uses the trained ONNX model.
builder.Services.AddSingleton<IMriAnalysisService, OnnxMriAnalysisService>();
builder.Services.AddScoped<IMriScanService, MriScanService>();

// Notifications.
var gmailAddress = builder.Configuration["Gmail:Address"];
var gmailAppPassword = builder.Configuration["Gmail:AppPassword"];

if (!string.IsNullOrWhiteSpace(gmailAddress) &&
    !string.IsNullOrWhiteSpace(gmailAppPassword))
{
    builder.Services.AddScoped<
        IEmailNotificationSender,
        GmailSmtpEmailNotificationSender>();
}
else
{
    builder.Services.AddScoped<
        IEmailNotificationSender,
        FakeEmailNotificationSender>();
}

builder.Services.AddScoped<ISmsNotificationSender, FakeSmsNotificationSender>();
builder.Services.AddScoped<INotificationService, NotificationService>();
builder.Services.AddScoped<INotificationRealtimeSender, SignalRNotificationSender>();
builder.Services.AddScoped<IPrescriptionPdfService, PrescriptionPdfService>();
builder.Services.AddSignalR();
builder.Services.AddHostedService<ReminderBackgroundService>();

builder.Services.AddControllersWithViews();

var app = builder.Build();

// Seed roles and admin account on application startup.
using (var scope = app.Services.CreateScope())
{
    var services = scope.ServiceProvider;

    try
    {
        await DbInitializer.SeedRolesAndAdminAsync(services);

        if (app.Environment.IsDevelopment() ||
            app.Configuration.GetValue<bool>("Seed:DemoData"))
        {
            await SeedData.SeedAsync(services);
        }
    }
    catch (Exception ex)
    {
        var logger = services.GetRequiredService<ILogger<Program>>();
        logger.LogError(
            ex,
            "An error occurred while seeding roles and the default admin account.");
    }
}

// Configure the HTTP request pipeline.
// Always route unhandled exceptions and HTTP status codes to friendly views (never expose stack traces).
app.UseExceptionHandler("/Home/Error");
app.UseStatusCodePagesWithReExecute("/Home/StatusCode", "?code={0}");

if (!app.Environment.IsDevelopment())
{
    app.UseHsts();
}

app.UseHttpsRedirection();

// Baseline security headers for every response.
app.Use(async (context, next) =>
{
    context.Response.Headers["X-Content-Type-Options"] = "nosniff";
    context.Response.Headers["X-Frame-Options"] = "DENY";
    context.Response.Headers["Referrer-Policy"] = "strict-origin-when-cross-origin";
    await next();
});

app.UseRouting();

app.UseAuthentication();
app.UseAuthorization();

app.MapHub<NotificationHub>("/hubs/notifications");

app.MapStaticAssets();

app.MapControllerRoute(
    name: "default",
    pattern: "{controller=Home}/{action=Index}/{id?}")
    .WithStaticAssets();

app.Run();