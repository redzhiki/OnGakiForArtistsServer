using System;
using System.Collections.Generic;

namespace OnGaki_Server.Infrastructure.Persistence;

public partial class TrackMetadatum
{
    public Guid TrackId { get; set; }

    public string? Isrc { get; set; }

    public string OngakiTrackCode { get; set; } = null!;

    public string? LanguageCode { get; set; }

    public string? Decription { get; set; }

    public string? Lyrics { get; set; }

    public string? CopyrightText { get; set; }

    public string? PhonogramCopyright { get; set; }

    public string? LabelName { get; set; }

    public string? PublisherName { get; set; }

    public DateOnly? OriginalRealeseDate { get; set; }

    public DateTime CreatedAt { get; set; }

    public DateTime UpdatedAt { get; set; }

    public virtual Track Track { get; set; } = null!;
}
