using Kalamak.Domain;
using Kalamak.Domain.Centers;
using Kalamak.Domain.Identity;
using Kalamak.Infrastructure.Persistence;
using Microsoft.EntityFrameworkCore;

namespace Kalamak.Infrastructure.Centers;

public static class CenterSeeder
{
    public static async Task SeedAsync(
        KalamakDbContext db,
        IEnumerable<ApplicationUser> centerAdmins,
        CancellationToken cancellationToken = default)
    {
        var center = await db.Centers.FirstOrDefaultAsync(x => x.IsPrimary, cancellationToken);
        if (center is null)
        {
            center = new Center
            {
                NameAr = "مركز الأنبا توماس",
                NameEn = "Anba Thomas Center",
                DescriptionAr = "مركز متخصص في علاج النطق والتخاطب.",
                DescriptionEn = "A specialized speech and language therapy center.",
                Status = CenterStatus.Approved,
                IsPrimary = true
            };
            db.Centers.Add(center);
            await db.SaveChangesAsync(cancellationToken);
        }

        foreach (var admin in centerAdmins.Where(x => !x.IsDeleted))
        {
            if (await db.CenterUsers.AnyAsync(
                    x => x.CenterId == center.Id && x.UserId == admin.Id, cancellationToken))
                continue;

            db.CenterUsers.Add(new CenterUser
            {
                CenterId = center.Id,
                UserId = admin.Id,
                Role = CenterUserRole.CenterAdmin,
                IsActive = true
            });
        }

        await db.SaveChangesAsync(cancellationToken);
    }
}
