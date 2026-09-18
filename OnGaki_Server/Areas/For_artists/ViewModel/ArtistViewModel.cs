using System.ComponentModel.DataAnnotations;

namespace OnGaki_Server.Areas.For_artists.ViewModel;

public class ArtistViewModel
{
    public Guid Id {get; set;} 

    [Required(ErrorMessage = "Enter Name")]
    [Display (Name = "Name")]
    public string Name {get; set;} = null!;

    [Required(ErrorMessage = "Enter slug")]
    [Display (Name = "Slug")]
    public string Slug {get; set;} = null!;

    [Display (Name = "Description")]
    public string? Description {get; set;}

    [Display (Name = "Country")]
    public string? CountryCode {get; set;}

    [Display (Name = "Verification status")]
    public VerificationStatus VerificationStatus {get; set;}

    public string? AvatarPath {get; set;}

    public string? HeaderPath {get; set;}

    public string? CardTheme {get; set;}

    [Display (Name = "Created at")]
    public DateTime CreatedAt {get; set;}

    [Display (Name = "Updated at")]
    public DateTime UpdatedAt {get; set;}
}

public enum VerificationStatus
{
    [Display (Name = "Unverified")]
    unverified = 1,
    [Display (Name = "Pending")]
    pending = 2,
    [Display (Name = "Verified")]
    verified = 3,
    [Display (Name = "Rejected")]
    rejected = 4
}
