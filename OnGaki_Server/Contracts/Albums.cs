namespace OnGaki_Server.Contracts
{
    public class AlbumModel
    {
        public Guid Id {get; set;}
        public string Title {get; set;} = null!;
        public string Slug {get; set;} = null!;
        public string AlbumType {get; set;} = null!;
        public DateTime PublishedAt {get; set;}
        public string CoverPath {get; set;} = null!;
        public string? Description {get; set;}
        public List<AlbumArtistModel> Artists {get; set;} = new();
        public List<AlbumTrackModel> Tracks {get; set;} = new();
    }

    public class AlbumListItemModel
    {
        public Guid Id {get; set;}
        public string Title {get; set;} = null!;
        public string Slug {get; set;} = null!;
        public string AlbumType {get; set;} = null!;
        public string CoverPath {get; set;} = null!;
    }

    public class AlbumTrackModel
    {
        public TrackListItemModel Track {get; set;} = null!;
        public int DisckNumber {get; set;}
        public int TrackNumber {get; set;}
    }

    public class AlbumArtistModel
    {
        public Guid Id {get; set;}
        public string Name {get; set;} = null!;
        public string Slug {get; set;} = null!;
        public string? AvatarPath {get; set;}
        public string ArtistRole {get; set;} = null!;
        public int Position {get; set;}
    }
}
