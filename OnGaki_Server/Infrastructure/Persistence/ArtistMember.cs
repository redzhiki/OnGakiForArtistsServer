using System;
using System.Collections.Generic;

namespace OnGaki_Server.Infrastructure.Persistence;

public partial class ArtistMember
{
    public Guid ArtistId { get; set; }

    public Guid UserId { get; set; }

    public string MemberRole { get; set; } = null!;

    public bool CanPublish { get; set; }

    public bool CanEditProfile { get; set; }

    public bool CanEditReleases { get; set; }

    public DateTime CreatedAt { get; set; }

    public virtual Artist Artist { get; set; } = null!;

    public virtual User User { get; set; } = null!;
}
