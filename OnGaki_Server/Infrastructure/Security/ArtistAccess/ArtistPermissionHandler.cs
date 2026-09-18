using Microsoft.AspNetCore.Authorization;
using Microsoft.EntityFrameworkCore;
using OnGaki_Server.Context;
using OnGaki_Server.Infrastructure.Persistence;

namespace OnGaki_Server.Infrastructure.Security.ArtistAccess;

public sealed class ArtistPermissionHandler : AuthorizationHandler<ArtistPermissionRequirement>
{
    private readonly OnGakiDbContext _db;
    private readonly ICurrentUser _currentUser;
    private readonly ICurrentArtist _currentArtist;

    public ArtistPermissionHandler(OnGakiDbContext db, ICurrentArtist currentArtist, ICurrentUser currentUser)
    {
        _db = db;
        _currentArtist = currentArtist;
        _currentUser = currentUser;
    }

    protected override async Task HandleRequirementAsync(AuthorizationHandlerContext context, 
        ArtistPermissionRequirement requirement)
    {
        if (!_currentUser.IsAuthenticated)
            return;

        var userId = _currentUser.Id;
        var artistId = _currentArtist.Id;

        if (artistId == Guid.Empty)
            return;

        var member = await _db.ArtistMembers
            .AsNoTracking()
            .Where(x => x.UserId == userId && x.ArtistId == artistId)
            .Select(x => new
            {
                x.MemberRole,
                x.CanEditProfile,
                x.CanEditReleases,
                x.CanPublish
            })
            .FirstOrDefaultAsync();

        if (member == null)
            return;

        var allowed = requirement.Permission switch
        {
            ArtisPermission.Access => true,

            ArtisPermission.EditProfile =>
                member.CanEditProfile,

            ArtisPermission.EditReleases =>
                member.CanEditReleases,

            ArtisPermission.PublishReleases =>
                member.CanPublish,
            
            ArtisPermission.ManageTeam =>
                member.MemberRole == "owner",
            
            _ => false
        };

        if (allowed)
            context.Succeed(requirement);
    }
}