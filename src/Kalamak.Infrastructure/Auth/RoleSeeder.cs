using Kalamak.Domain.Identity;
using Microsoft.AspNetCore.Identity;

namespace Kalamak.Infrastructure.Auth;

public static class RoleSeeder
{
    public static readonly string[] Roles =
    [
        "Parent",
        "CenterAdmin",
        "Specialist",
        "Receptionist",
        "PlatformAdmin"
    ];

    public static async Task SeedAsync(RoleManager<ApplicationRole> roleManager)
    {
        foreach (var role in Roles)
        {
            if (!await roleManager.RoleExistsAsync(role))
            {
                var result = await roleManager.CreateAsync(new ApplicationRole(role));
                if (!result.Succeeded)
                    throw new InvalidOperationException(
                        $"ROLE_SEED_FAILED:{role}:{string.Join(",", result.Errors.Select(x => x.Code))}");
            }
        }
    }
}
