using System;
using System.Collections.Generic;

namespace OnGaki_Server.Infrastructure.Persistence;

public partial class Tag
{
    public Guid Id { get; set; }

    public string Name { get; set; } = null!;

    public string Slug { get; set; } = null!;

    public string TagType { get; set; } = null!;

    public DateTime CreatedAt { get; set; }

    public virtual ICollection<TrackTag> TrackTags { get; set; } = new List<TrackTag>();
}
