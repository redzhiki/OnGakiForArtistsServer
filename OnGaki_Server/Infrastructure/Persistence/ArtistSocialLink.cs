using System;
using System.Collections.Generic;

namespace OnGaki_Server.Infrastructure.Persistence;

public partial class ArtistSocialLink
{
    public Guid Id { get; set; }

    public Guid ArtistId { get; set; }

    public string Platform { get; set; } = null!;

    public string Url { get; set; } = null!;

    public int Position { get; set; }

    public DateTime CreatedAt { get; set; }

    public virtual Artist Artist { get; set; } = null!;
}
