using System.ComponentModel.DataAnnotations;
using OnGaki_Server.Infrastructure.Persistence;

namespace OnGaki_Server.Areas.For_artists.ViewModel;

public class TrackCreateViewModel
{
    [Required, StringLength(250)]
    public string Title { get; set; } = string.Empty;
    [Required, StringLength(270), RegularExpression(@"^[a-zA-Z0-9_-]+$",
        ErrorMessage = "Use letters, numbers, underscores or hyphens only.")]
    public string Slug { get; set; } = string.Empty;
    [Display(Name = "Explicit lyrics")]
    public bool IsExplicit { get; set; }

    [Display(Name = "Release date and time")]
    public DateTime? ReleaseAt { get; set; }

    [Required(ErrorMessage = "Choose an MP3 or FLAC file."), Display(Name = "Audio file")]
    public IFormFile? Audio { get; set; }
}

public class TrackManageViewModel
{
    public Track Track { get; set; } = null!;
    public Guid ArtistId { get; set; }
    public string? Search { get; set; }
    public string? ContributorSearch { get; set; }
    public string? TagSearch { get; set; }
    public string? TagType { get; set; }
    public List<string> TagTypes { get; set; } = new();
    public List<Artist> Artists { get; set; } = new();
    public List<Contributor> Contributors { get; set; } = new();
    public List<Tag> Tags { get; set; } = new();
}

public class ContributorCreateViewModel
{
    [Required, StringLength(150)]
    public string Name { get; set; } = string.Empty;
    public Guid? TrackId { get; set; }
}

public class TagCreateViewModel
{
    [Required, StringLength(80)]
    public string Name { get; set; } = string.Empty;
    [Required, StringLength(100), RegularExpression(@"^[a-zA-Z0-9_-]+$",
        ErrorMessage = "Use letters, numbers, underscores or hyphens only.")]
    public string Slug { get; set; } = string.Empty;
    public Guid? TrackId { get; set; }
}
