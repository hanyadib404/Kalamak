using Kalamak.Worker;
using Kalamak.Infrastructure.Persistence;
using Hangfire;
using Microsoft.EntityFrameworkCore;

var builder = Host.CreateApplicationBuilder(args);
builder.Services.AddDbContext<KalamakDbContext>(options =>
    options.UseSqlServer(
        builder.Configuration.GetConnectionString("Kalamak"),
        sql => sql.MigrationsAssembly(typeof(KalamakDbContext).Assembly.FullName)));
builder.Services.AddHangfire(configuration => configuration
    .SetDataCompatibilityLevel(CompatibilityLevel.Version_180)
    .UseSimpleAssemblyNameTypeSerializer()
    .UseRecommendedSerializerSettings()
    .UseSqlServerStorage(builder.Configuration.GetConnectionString("Kalamak")));
builder.Services.AddHangfireServer();
builder.Services.AddHostedService<Worker>();

var host = builder.Build();
host.Run();
