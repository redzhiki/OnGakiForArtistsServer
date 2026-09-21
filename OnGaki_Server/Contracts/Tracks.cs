namespace OnGaki_Server.Contracts
{
    public class TrackModel
    {
        public Guid Id {get; set;}
        public string Title {get; set;} = null!;
        public string Slug {get; set;} = null!;
        public string AudioPath {get; set;} = null!;
        public int DurationMs {get; set;}
        public bool IsExlicit {get; set;}
        public List<TrackArtistModel> Artists {get; set;} = new();
    }

    public class TrackListItemModel
    {
        public Guid Id {get; set;}
        public string Title {get; set;} = null!;
        public string Slug {get; set;} = null!;
        public bool IsExlicit {get; set;}
        public string Artists {get; set;} = null!;
    }

    public class TrackArtistModel
    {
        public Guid ArtistId {get; set;}
        public string Name {get; set;} = null!;
        public string Slug {get; set;} = null!;
        public string? AvatarPath {get; set;}
        public string ArtistRole {get; set;} = null!;
        public int Position {get; set;}
    }
}
