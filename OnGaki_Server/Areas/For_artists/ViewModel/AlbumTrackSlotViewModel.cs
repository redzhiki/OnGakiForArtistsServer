using System.ComponentModel.DataAnnotations;

namespace OnGaki_Server.Areas.For_artists.ViewModel;

public class AlbumTrackSlotViewModel
{
    public Guid Id {get; set;}
    public Guid AlbumId {get; set;}
    public Guid? TrackId {get; set;}
    [Range(1, short.MaxValue, ErrorMessage = "Disc number must be greater than zero.")]
    [Display (Name = "Disc number")]
    public short DiskNumber {get; set;} = 1;
    [Range(1, short.MaxValue, ErrorMessage = "Track number must be greater than zero.")]
    [Display (Name = "Track number")]
    public short TrackNumber {get; set;}
    [StringLength(200)]
    [Display (Name = "Placeholder title")]
    public string? PlaceholderTitle {get; set;}
    [Display (Name = "Is visible before")]
    public bool IsVisibleBefore {get; set;} = false;
    [Display (Name = "Show title before release")]
    public bool ShowTitleBeforeRelease {get; set;} = false;
    [Display (Name = "Visible from")]
    public DateTime? VisibleFrom {get; set;}
    [Display (Name = "Create at")]
    public DateTime CreatedAt {get; set;}
}