using System.ComponentModel.DataAnnotations;

namespace OnGaki_Server.Areas.For_artists.ViewModel;

public class ReleaseViewModel()
{
    public Guid Id {get; set;}
    public string? ExistingCoverPath { get; set; }

    [Required(ErrorMessage = "Enter title")]
    [StringLength(500)]
    [Display(Name = "Title")]
    public string Title {get; set;} = null!;

    [Required(ErrorMessage = "Enter slug")]
    [StringLength(520)]
    [RegularExpression(@"^[a-zA-Z0-9_-]+$", ErrorMessage = "Use letters, numbers, underscores or hyphens only.")]
    [Display(Name = "Slug")]
    public string Slug {get; set;} = null!;

    [Required(ErrorMessage = "Choose type")]
    [EnumDataType(typeof(AlbumType))]
    [Display(Name = "Release type")]
    public AlbumType? AlbumType {get; set;}

    public AlbumStatus AlbumStatus {get; set;} = AlbumStatus.draft;

    [Display(Name = "Release at")]
    public DateTime? ReleaseAt {get;set;}

    [Display(Name = "Published at")]
    public DateTime? PublishedAt {get; set;}

    [Display(Name = "Visible from")]
    public DateTime? VisibleFrom {get; set;}

    [Display(Name = "Cover")]
    public IFormFile? Cover {get; set;}

    [Display(Name = "Description")]
    public string? Description {get; set;}
}

public enum AlbumType
{
    [Display(Name = "Single")]
    single = 1,
    [Display(Name = "EP")]
    ep = 2,
    [Display(Name = "Album")]
    album = 3,
    [Display(Name = "Compilation")]
    compilation = 4
}

public enum AlbumStatus
{
    draft = 1,
    pre_release = 2,
    testing = 3,
    published = 4,
    archived = 5
}