using System;
using System.Collections.Generic;

namespace OnGaki_Server.Infrastructure.Persistence;

public partial class AlbumTrackSlot
{
    public Guid Id { get; set; }

    public Guid AlbumId { get; set; }

    public Guid? TrackId { get; set; }

    public int DiscNumber { get; set; }

    public int TrackNumber { get; set; }

    public string? PlaceholderTitle { get; set; }

    public bool IsVisibleBeforeRelease { get; set; }

    public bool ShowTitleBeforeRealese { get; set; }

    public DateTime? VisibleFrom { get; set; }

    public DateTime CreatedAt { get; set; }

    public virtual Album Album { get; set; } = null!;

    public virtual Track? Track { get; set; }
}
