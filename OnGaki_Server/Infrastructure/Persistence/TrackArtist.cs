using System;
using System.Collections.Generic;

namespace OnGaki_Server.Infrastructure.Persistence;

public partial class TrackArtist
{
    public Guid TrackId { get; set; }

    public Guid ArtistId { get; set; }

    public string ArtistRole { get; set; } = null!;

    public int Position { get; set; }

    public virtual Artist Artist { get; set; } = null!;

    public virtual Track Track { get; set; } = null!;
}
