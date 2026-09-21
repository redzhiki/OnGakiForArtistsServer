using System.ComponentModel.DataAnnotations;
using Microsoft.AspNetCore.Mvc.ModelBinding.Validation;
using OnGaki_Server.Infrastructure.Persistence;

namespace OnGaki_Server.Areas.For_artists.ViewModel;

public class ArtistProfileInput
{
    [Required, StringLength(220)]
    [RegularExpression(@"^[a-zA-Z0-9_-]+$", ErrorMessage = "Use letters, numbers, underscores or hyphens only.")]
    public string Slug { get; set; } = string.Empty;

    public string? Description { get; set; }
    public IFormFile? Avatar { get; set; }
    public IFormFile? Header { get; set; }
}

public class ArtistGalleryInput
{
    [Required]
    public IFormFile? Image { get; set; }

    [StringLength(150)]
    public string? Title { get; set; }
    public string? Description { get; set; }

    [Range(0, int.MaxValue)]
    public int Position { get; set; }
}

public class ArtistSocialInput
{
    public Guid? Id { get; set; }

    [Required, StringLength(50)]
    public string Platform { get; set; } = string.Empty;

    [Required, Url]
    public string Url { get; set; } = string.Empty;

    [Range(0, int.MaxValue)]
    public int Position { get; set; }
}

public class ArtistProfileViewModel
{
    public Guid ArtistId { get; set; }
    public string Name { get; set; } = string.Empty;
    public string? AvatarPath { get; set; }
    public string? HeaderPath { get; set; }
    public ArtistProfileInput Profile { get; set; } = new();
    public ArtistGalleryInput Gallery { get; set; } = new();
    public ArtistSocialInput Social { get; set; } = new();

    [ValidateNever]
    public List<ArtistGalleryImage> GalleryImages { get; set; } = new();

    [ValidateNever]
    public List<ArtistSocialLink> SocialLinks { get; set; } = new();
}
