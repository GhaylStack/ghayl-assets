using Microsoft.AspNetCore.Identity;

namespace GhaylAssets.Modules.Identity.Domain;

[GhaylAssets.Framework.Core.StoredName("FshRoleClaim")]
public class GhaylRoleClaim : IdentityRoleClaim<string>
{
    public string? CreatedBy { get; init; }
    public DateTimeOffset CreatedOn { get; init; }
}