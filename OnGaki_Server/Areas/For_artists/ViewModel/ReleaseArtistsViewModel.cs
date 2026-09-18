using OnGaki_Server.Infrastructure.Persistence;

namespace OnGaki_Server.Areas.For_artists.ViewModel;

public class ReleaseArtistsViewModel
{
    public Guid AlbumId { get; set; }
    public string AlbumTitle { get; set; } = string.Empty;
    public Guid CurrentArtistId { get; set; }
    public string? Search { get; set; }
    public List<AlbumArtist> Members { get; set; } = new();
    public List<Artist> SearchResults { get; set; } = new();
}
