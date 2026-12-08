using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Design;

namespace Kalamak.Infrastructure.Persistence;

public sealed class KalamakDbContextFactory : IDesignTimeDbContextFactory<KalamakDbContext>
{
    public KalamakDbContext CreateDbContext(string[] args)
    {
        var options = new DbContextOptionsBuilder<KalamakDbContext>()
            .UseSqlServer(
                "Server=(localdb)\\MSSQLLocalDB;Database=KalamakDB;Trusted_Connection=True;TrustServerCertificate=True",
                x => x.MigrationsAssembly(typeof(KalamakDbContext).Assembly.FullName))
            .Options;

        return new KalamakDbContext(options);
    }
}
