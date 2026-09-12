using System;
using System.Collections.Generic;

namespace OnGaki_Server.Infrastructure.Persistence;

public partial class ArtistGalleryImage
{
    public Guid Id { get; set; }

    public Guid ArtistId { get; set; }

    public string ImagePath { get; set; } = null!;

    public string? Title { get; set; }

    public string? Description { get; set; }

    public int Position { get; set; }

    public DateTime CreatedAt { get; set; }

    public virtual Artist Artist { get; set; } = null!;
}
