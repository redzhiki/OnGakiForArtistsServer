using System;
using System.Collections.Generic;

namespace OnGaki_Server.Infrastructure.Persistence;

public partial class Album
{
    public Guid Id { get; set; }

    public string Title { get; set; } = null!;

    public string Slug { get; set; } = null!;

    public string AlbumType { get; set; } = null!;

    public string Status { get; set; } = null!;

    public DateTime? RealeseAt { get; set; }

    public DateTime? PublishedAt { get; set; }

    public DateTime? VisibleFrom { get; set; }

    public string? CoverPath { get; set; }

    public string? Decription { get; set; }

    public Guid? CreatedByUserId { get; set; }

    public DateTime CreatedAt { get; set; }

    public DateTime UpdatedAt { get; set; }

    public virtual ICollection<AlbumArtist> AlbumArtists { get; set; } = new List<AlbumArtist>();

    public virtual ICollection<AlbumCountryExclusion> AlbumCountryExclusions { get; set; } = new List<AlbumCountryExclusion>();

    public virtual ICollection<AlbumTrackSlot> AlbumTrackSlots { get; set; } = new List<AlbumTrackSlot>();

    public virtual User? CreatedByUser { get; set; }
}
