using System;
using System.Collections.Generic;

namespace OnGaki_Server.Infrastructure.Persistence;

public partial class TrackTag
{
    public Guid TrackId { get; set; }

    public Guid TagId { get; set; }

    public Guid? AddedByUserId { get; set; }

    public DateTime CreatedAt { get; set; }

    public virtual User? AddedByUser { get; set; }

    public virtual Tag Tag { get; set; } = null!;

    public virtual Track Track { get; set; } = null!;
}
