using Microsoft.AspNetCore.Authorization;

namespace OnGaki_Server.Infrastructure.Security.ArtistAccess;

public sealed class ArtistPermissionRequirement : IAuthorizationRequirement
{
    public ArtisPermission Permission {get;}

    public ArtistPermissionRequirement(ArtisPermission permission)
    {
        Permission = permission;
    }
}