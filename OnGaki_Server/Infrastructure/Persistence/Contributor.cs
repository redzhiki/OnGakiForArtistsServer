using System;
using System.Collections.Generic;

namespace OnGaki_Server.Infrastructure.Persistence;

public partial class Contributor
{
    public Guid Id { get; set; }

    public string Name { get; set; } = null!;

    public Guid? LinkedArtistId { get; set; }

    public Guid? LinkedUserId { get; set; }

    public DateTime CreatedAt { get; set; }

    public virtual Artist? LinkedArtist { get; set; }

    public virtual User? LinkedUser { get; set; }

    public virtual ICollection<TrackContributor> TrackContributors { get; set; } = new List<TrackContributor>();
}
