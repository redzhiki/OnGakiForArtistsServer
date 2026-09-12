using System;
using System.Collections.Generic;

namespace OnGaki_Server.Infrastructure.Persistence;

public partial class TrackAudioFeature
{
    public Guid TrackId { get; set; }

    public decimal? Bpm { get; set; }

    public string? MusicalKey { get; set; }

    public string? MusicalMode { get; set; }

    public decimal? Energy { get; set; }

    public decimal? Daceability { get; set; }

    public decimal? Valence { get; set; }

    public decimal? Acousticness { get; set; }

    public decimal? Liveness { get; set; }

    public decimal? Speechiness { get; set; }

    public decimal? LoundnessDb { get; set; }

    public DateTime CreatedAt { get; set; }

    public DateTime UpdatedAt { get; set; }

    public virtual Track Track { get; set; } = null!;
}
