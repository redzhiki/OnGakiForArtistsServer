using System.ComponentModel.DataAnnotations;
using Microsoft.AspNetCore.Mvc.ModelBinding.Validation;
using OnGaki_Server.Infrastructure.Persistence;

namespace OnGaki_Server.Areas.For_artists.ViewModel;

public class CountryExlusionsViewModel
{
    public Guid AlbumId {get; set;}
    public Guid ArtistId { get; set; }
    [ValidateNever]
    public string AlbumTitle { get; set; } = string.Empty;
    [ValidateNever]
    public List<Country> Countries { get; set; } = new();
    [ValidateNever]
    public List<AlbumCountryExclusion> Exclusions { get; set; } = new();
    [Display (Name = "Country")]
    [Required(ErrorMessage = "Enter country code")]
    [RegularExpression(@"^[A-Za-z]{2}$", ErrorMessage = "Select a valid country.")]
    public string CountryCode {get; set;} = null!;

    public Guid AddedByUserId {get; set;}

    [Display (Name = "Reason")]
    [Required(ErrorMessage = "Enter the reason")]
    public string Reason {get; set;} = null!;
}
