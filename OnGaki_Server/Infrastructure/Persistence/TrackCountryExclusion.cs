using System;
using System.Collections.Generic;

namespace OnGaki_Server.Infrastructure.Persistence;

public partial class TrackCountryExclusion
{
    public Guid TrackId { get; set; }

    public string CountryCode { get; set; } = null!;

    public Guid? AddedByUserId { get; set; }

    public string? Reason { get; set; }

    public DateTime CreatedAt { get; set; }

    public virtual User? AddedByUser { get; set; }

    public virtual Country CountryCodeNavigation { get; set; } = null!;

    public virtual Track Track { get; set; } = null!;
}
