using Kalamak.Infrastructure.Persistence;
using Kalamak.Application.Auth;
using Kalamak.Application.Centers;
using Kalamak.Application.Children;
using Kalamak.Application.Appointments;
using Kalamak.Application.Notifications;
using Kalamak.Application.Social;
using Kalamak.Application.Progress;
using Kalamak.Application.Admin;
using Kalamak.Domain.Identity;
using Kalamak.Infrastructure.Auth;
using Kalamak.Infrastructure.Centers;
using Kalamak.Infrastructure.Children;
using Kalamak.Infrastructure.Appointments;
using Kalamak.Infrastructure.Notifications;
using Kalamak.Infrastructure.Social;
using Kalamak.Infrastructure.Progress;
using Kalamak.Infrastructure.Admin;
using Kalamak.API.Hubs;
using Hangfire;
using Microsoft.AspNetCore.Authentication.JwtBearer;
using Microsoft.AspNetCore.Identity;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.FileProviders;
using Microsoft.IdentityModel.Tokens;
using System.Text;

var builder = WebApplication.CreateBuilder(args);
var uploadsDirectory = Path.Combine(builder.Environment.ContentRootPath, "wwwroot", "uploads");
var postImagesDirectory = Path.Combine(uploadsDirectory, "posts");
Directory.CreateDirectory(postImagesDirectory);

// Add services to the container.

builder.Services.AddControllers();
builder.Services.AddDbContext<KalamakDbContext>(options =>
    options.UseSqlServer(
        builder.Configuration.GetConnectionString("Kalamak"),
        sql => sql.MigrationsAssembly(typeof(KalamakDbContext).Assembly.FullName)));
builder.Services.AddIdentityCore<ApplicationUser>(options =>
    {
        options.Password.RequiredLength = 10;
        options.Password.RequireDigit = true;
        options.Password.RequireLowercase = true;
        options.Password.RequireUppercase = true;
        options.Password.RequireNonAlphanumeric = true;
        options.Lockout.AllowedForNewUsers = true;
        options.Lockout.MaxFailedAccessAttempts = 5;
        options.User.RequireUniqueEmail = true;
    })
    .AddRoles<ApplicationRole>()
    .AddEntityFrameworkStores<KalamakDbContext>()
    .AddSignInManager()
    .AddDefaultTokenProviders();

var signingKey = builder.Configuration["Jwt:SigningKey"];
if (string.IsNullOrWhiteSpace(signingKey))
    throw new InvalidOperationException("JWT_SIGNING_KEY_NOT_CONFIGURED");

builder.Services.AddAuthentication(options =>
    {
        options.DefaultAuthenticateScheme = JwtBearerDefaults.AuthenticationScheme;
        options.DefaultChallengeScheme = JwtBearerDefaults.AuthenticationScheme;
    })
    .AddJwtBearer(options =>
    {
        options.MapInboundClaims = false;
        options.Events = new JwtBearerEvents
        {
            OnMessageReceived = context =>
            {
                var accessToken = context.Request.Query["access_token"];
                if (!string.IsNullOrEmpty(accessToken) &&
                    context.HttpContext.Request.Path.StartsWithSegments("/hubs/notifications"))
                {
                    context.Token = accessToken.ToString();
                }

                return Task.CompletedTask;
            }
        };
        options.TokenValidationParameters = new TokenValidationParameters
        {
        ValidateIssuer = true,
        ValidateAudience = true,
        ValidateLifetime = true,
        ValidateIssuerSigningKey = true,
        ValidIssuer = builder.Configuration["Jwt:Issuer"],
        ValidAudience = builder.Configuration["Jwt:Audience"],
        RoleClaimType = "role",
        IssuerSigningKey = new SymmetricSecurityKey(Encoding.UTF8.GetBytes(signingKey)),
        ClockSkew = TimeSpan.FromSeconds(30)
        };
    });

builder.Services.AddAuthorization(options =>
{
    options.AddPolicy("ParentOnly", policy => policy.RequireRole("Parent"));
    options.AddPolicy("CenterStaff", policy => policy.RequireRole("CenterAdmin", "Receptionist", "Specialist"));
    options.AddPolicy("CenterAdminOnly", policy => policy.RequireRole("CenterAdmin"));
    options.AddPolicy("SpecialistOnly", policy => policy.RequireRole("Specialist"));
    options.AddPolicy("ReceptionistOnly", policy => policy.RequireRole("Receptionist"));
    options.AddPolicy("PlatformAdminOnly", policy => policy.RequireRole("PlatformAdmin"));
});

builder.Services.AddScoped<IAuthService, AuthService>();
builder.Services.AddScoped<ICenterService, CenterService>();
builder.Services.AddScoped<ICenterAdminCareService, CenterAdminCareService>();
builder.Services.AddScoped<IChildService, ChildService>();
builder.Services.AddScoped<IAppointmentService, AppointmentService>();
builder.Services.AddScoped<INotificationService, NotificationService>();
builder.Services.AddScoped<ISocialService, SocialService>();
builder.Services.AddSingleton<IPostImageStorage>(_ => new FileSystemPostImageStorage(
    postImagesDirectory));
builder.Services.AddScoped<IProgressService, ProgressService>();
builder.Services.AddScoped<IAdministrationService, AdministrationService>();
builder.Services.AddSignalR();
builder.Services.AddHangfire(configuration => configuration
    .SetDataCompatibilityLevel(CompatibilityLevel.Version_180)
    .UseSimpleAssemblyNameTypeSerializer()
    .UseRecommendedSerializerSettings()
    .UseSqlServerStorage(builder.Configuration.GetConnectionString("Kalamak")));
builder.Services.AddHealthChecks();
builder.Services.AddEndpointsApiExplorer();
builder.Services.AddSwaggerGen();

var app = builder.Build();

using (var scope = app.Services.CreateScope())
{
    var db = scope.ServiceProvider.GetRequiredService<KalamakDbContext>();
    await db.Database.MigrateAsync();
    var roleManager = scope.ServiceProvider.GetRequiredService<RoleManager<ApplicationRole>>();
    await RoleSeeder.SeedAsync(roleManager);
    var userManager = scope.ServiceProvider.GetRequiredService<UserManager<ApplicationUser>>();
    var centerAdmins = await userManager.GetUsersInRoleAsync("CenterAdmin");
    await CenterSeeder.SeedAsync(db, centerAdmins);
}

// Configure the HTTP request pipeline.

app.UseHttpsRedirection();
app.UseStaticFiles(new StaticFileOptions
{
    FileProvider = new PhysicalFileProvider(uploadsDirectory),
    RequestPath = "/api/v1/uploads"
});

app.UseAuthentication();
app.UseAuthorization();

app.MapControllers();
app.MapHealthChecks("/health");
app.MapHub<NotificationsHub>("/hubs/notifications");
app.UseSwagger();
app.UseSwaggerUI();

app.Run();
