using System;
using System.Collections.Generic;

namespace OnGaki_Server.Infrastructure.Persistence;

public partial class Track
{
    public Guid Id { get; set; }

    public string Title { get; set; } = null!;

    public string Slug { get; set; } = null!;

    public string Status { get; set; } = null!;

    public DateTime? RealeseAt { get; set; }

    public DateTime? PublishedAt { get; set; }

    public string AudioPath { get; set; } = null!;

    public int? DurationMs { get; set; }

    public bool IsExlicit { get; set; }

    public Guid? CreatedByUserId { get; set; }

    public DateTime CreatedAt { get; set; }

    public DateTime UpdatedAt { get; set; }

    public virtual ICollection<AlbumTrackSlot> AlbumTrackSlots { get; set; } = new List<AlbumTrackSlot>();

    public virtual User? CreatedByUser { get; set; }

    public virtual ICollection<TrackArtist> TrackArtists { get; set; } = new List<TrackArtist>();

    public virtual TrackAudioFeature? TrackAudioFeature { get; set; }

    public virtual ICollection<TrackContributor> TrackContributors { get; set; } = new List<TrackContributor>();

    public virtual ICollection<TrackCountryExclusion> TrackCountryExclusions { get; set; } = new List<TrackCountryExclusion>();

    public virtual TrackMetadatum? TrackMetadatum { get; set; }

    public virtual TrackSource? TrackSource { get; set; }

    public virtual ICollection<TrackTag> TrackTags { get; set; } = new List<TrackTag>();
}
