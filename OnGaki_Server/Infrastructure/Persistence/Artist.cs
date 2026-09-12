using System;
using System.Collections.Generic;

namespace OnGaki_Server.Infrastructure.Persistence;

public partial class Artist
{
    public Guid Id { get; set; }

    public string Name { get; set; } = null!;

    public string Slug { get; set; } = null!;

    public string? Description { get; set; }

    public string? CountryCode { get; set; }

    public string VerificationStatus { get; set; } = null!;

    public string? AvatarPath { get; set; }

    public string? HeaderPath { get; set; }

    public string? CardTheme { get; set; }

    public DateTime CreatedAt { get; set; }

    public DateTime UpdatedAt { get; set; }

    public virtual ICollection<AlbumArtist> AlbumArtists { get; set; } = new List<AlbumArtist>();

    public virtual ICollection<ArtistGalleryImage> ArtistGalleryImages { get; set; } = new List<ArtistGalleryImage>();

    public virtual ICollection<ArtistMember> ArtistMembers { get; set; } = new List<ArtistMember>();

    public virtual ICollection<ArtistSocialLink> ArtistSocialLinks { get; set; } = new List<ArtistSocialLink>();

    public virtual ICollection<Contributor> Contributors { get; set; } = new List<Contributor>();

    public virtual Country? CountryCodeNavigation { get; set; }

    public virtual ICollection<TrackArtist> TrackArtists { get; set; } = new List<TrackArtist>();
}
