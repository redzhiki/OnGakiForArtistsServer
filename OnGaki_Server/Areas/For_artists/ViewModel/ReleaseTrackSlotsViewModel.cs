using OnGaki_Server.Infrastructure.Persistence;

namespace OnGaki_Server.Areas.For_artists.ViewModel;

public class ReleaseTrackSlotsViewModel
{
    public Guid AlbumId { get; set; }
    public Guid ArtistId { get; set; }
    public Guid? SelectedSlotId { get; set; }
    public string? Search { get; set; }
    public List<AlbumTrackSlot> Slots { get; set; } = new();
    public List<Track> SearchResults { get; set; } = new();
    public AlbumTrackSlotViewModel Input { get; set; } = new();
}
