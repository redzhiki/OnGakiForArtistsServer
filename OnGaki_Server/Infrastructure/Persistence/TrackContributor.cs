using System;
using System.Collections.Generic;

namespace OnGaki_Server.Infrastructure.Persistence;

public partial class TrackContributor
{
    public Guid TrackId { get; set; }

    public Guid ContributorId { get; set; }

    public string ContributionRole { get; set; } = null!;

    public int Position { get; set; }

    public virtual Contributor Contributor { get; set; } = null!;

    public virtual Track Track { get; set; } = null!;
}
