using System;
using System.Collections.Generic;

namespace OnGaki_Server.Infrastructure.Persistence;

public partial class AlbumArtist
{
    public Guid AlbumId { get; set; }

    public Guid ArtistId { get; set; }

    public string ArtistRole { get; set; } = null!;

    public int Position { get; set; }

    public virtual Album Album { get; set; } = null!;

    public virtual Artist Artist { get; set; } = null!;
}
