using System;
using System.Collections.Generic;

namespace OnGaki_Server.Infrastructure.Persistence;

public partial class TrackSource
{
    public Guid TrackId { get; set; }

    public string SourceType { get; set; } = null!;

    public string? SourceName { get; set; }

    public string? ExternalSourceId { get; set; }

    public string? DistributorName { get; set; }

    public Guid? UploadedByUserId { get; set; }

    public DateTime CreatedAt { get; set; }

    public virtual Track Track { get; set; } = null!;

    public virtual User? UploadedByUser { get; set; }
}
