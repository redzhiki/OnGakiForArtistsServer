using System;
using System.Collections.Generic;

namespace OnGaki_Server.Infrastructure.Persistence;

public partial class User
{
    public Guid Id { get; set; }

    public string Email { get; set; } = null!;

    public string Phone { get; set; } = null!;

    public string PasswordHash { get; set; } = null!;

    public string Username { get; set; } = null!;

    public short RoleId { get; set; }

    public string? CountryCode { get; set; }

    public string? AvatarPath { get; set; }

    public bool IsActive { get; set; }

    public DateTime CreatedAt { get; set; }

    public DateTime UpdatedAt { get; set; }

    public virtual ICollection<AlbumCountryExclusion> AlbumCountryExclusions { get; set; } = new List<AlbumCountryExclusion>();

    public virtual ICollection<Album> Albums { get; set; } = new List<Album>();

    public virtual ICollection<ArtistMember> ArtistMembers { get; set; } = new List<ArtistMember>();

    public virtual ICollection<Contributor> Contributors { get; set; } = new List<Contributor>();

    public virtual Country? CountryCodeNavigation { get; set; }

    public virtual Role Role { get; set; } = null!;

    public virtual ICollection<TrackCountryExclusion> TrackCountryExclusions { get; set; } = new List<TrackCountryExclusion>();

    public virtual ICollection<TrackSource> TrackSources { get; set; } = new List<TrackSource>();

    public virtual ICollection<TrackTag> TrackTags { get; set; } = new List<TrackTag>();

    public virtual ICollection<Track> Tracks { get; set; } = new List<Track>();
}
