using Microsoft.AspNetCore.Authorization;

namespace OnGaki_Server.Infrastructure.Security.ArtistAccess;

public static class ArtistAuthorizationExtensions
{
    public static IServiceCollection AddArtistAuthorization(this IServiceCollection services)
    {
        services.AddAuthorization(options =>
        {
            AddPolicy(
                options,
                ArtistPolicies.Acces,
                ArtisPermission.Access
            );

            AddPolicy(
                options,
                ArtistPolicies.EditProfile,
                ArtisPermission.EditProfile
            );

            AddPolicy(
                options,
                ArtistPolicies.EditReleases,
                ArtisPermission.EditReleases
            );

            AddPolicy(
                options,
                ArtistPolicies.PublishReleases,
                ArtisPermission.PublishReleases
            );


            AddPolicy(
                options,
                ArtistPolicies.ManageTeam,
                ArtisPermission.ManageTeam
            );
        });

        services.AddScoped<
            IAuthorizationHandler,
            ArtistPermissionHandler>();

        return services;
    }

    private static void AddPolicy(
        AuthorizationOptions options,
        string name, 
        ArtisPermission permission
    )
    {
        options.AddPolicy(name, policy =>
        {
            policy.RequireAuthenticatedUser();

            policy.AddRequirements(
                new ArtistPermissionRequirement(permission)
            );
        });
    }
}