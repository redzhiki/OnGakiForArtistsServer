using System;
using System.Collections.Generic;

namespace OnGaki_Server.Infrastructure.Persistence;

public partial class Country
{
    public string Code { get; set; } = null!;

    public string Name { get; set; } = null!;

    public virtual ICollection<AlbumCountryExclusion> AlbumCountryExclusions { get; set; } = new List<AlbumCountryExclusion>();

    public virtual ICollection<Artist> Artists { get; set; } = new List<Artist>();

    public virtual ICollection<TrackCountryExclusion> TrackCountryExclusions { get; set; } = new List<TrackCountryExclusion>();

    public virtual ICollection<User> Users { get; set; } = new List<User>();
}
