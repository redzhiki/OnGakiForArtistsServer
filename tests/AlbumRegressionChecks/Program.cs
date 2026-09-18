using System.ComponentModel.DataAnnotations;
using System.Reflection;
using Microsoft.AspNetCore.Http;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Logging.Abstractions;
using OnGaki_Server.Areas.For_artists.Controllers;
using OnGaki_Server.Areas.For_artists.ViewModel;
using OnGaki_Server.Context;
using OnGaki_Server.Helper;
using OnGaki_Server.Infrastructure.Persistence;
using SixLabors.ImageSharp;
using SixLabors.ImageSharp.PixelFormats;

var passed = 0;
void Check(bool condition, string name)
{
    if (!condition) throw new Exception("FAIL: " + name);
    passed++;
    Console.WriteLine("PASS: " + name);
}
bool Valid(object model)
{
    return Validator.TryValidateObject(model, new ValidationContext(model), new List<ValidationResult>(), true);
}
ReleaseViewModel Release() => new() { Title = "Example", Slug = "example-release", AlbumType = AlbumType.album };
Check(Valid(Release()), "optional dates and cover can be empty");
var invalid = Release(); invalid.AlbumType = (AlbumType)999;
Check(!Valid(invalid), "undefined release type rejected");
invalid = Release(); invalid.Slug = "bad slug";
Check(!Valid(invalid), "invalid slug rejected");
invalid = Release(); invalid.Title = new string('x', 501);
Check(!Valid(invalid), "database title limit validated");
Check(Valid(new AlbumTrackSlotViewModel { TrackNumber = 1 }), "slot without TrackId accepted");
Check(!Valid(new AlbumTrackSlotViewModel { DiskNumber = 0, TrackNumber = 1 }), "zero disc rejected");
Check(!Valid(new AlbumTrackSlotViewModel { TrackNumber = -1 }), "negative track position rejected");
Check(Valid(new CountryExlusionsViewModel { CountryCode = "RU", Reason = "Licensing" }), "two-letter country accepted");
Check(!Valid(new CountryExlusionsViewModel { CountryCode = "RUS", Reason = "Licensing" }), "invalid country code rejected");

async Task<bool> ImageValid(int width, int height)
{
    using var image = new Image<Rgba32>(width, height);
    using var stream = new MemoryStream();
    await image.SaveAsPngAsync(stream);
    stream.Position = 0;
    var file = new FormFile(stream, 0, stream.Length, "Cover", "cover.png");
    return (await Imagehelper.CheckImage(file)).IsSuccess;
}
Check(await ImageValid(100, 100), "square cover accepted");
Check(!await ImageValid(150, 100), "rectangular cover rejected (integer division regression)");
using (var invalidStream = new MemoryStream(new byte[] { 1, 2, 3, 4 }))
{
    Check(!(await Imagehelper.CheckImage(new FormFile(invalidStream, 0, 4, "Cover", "cover.png"))).IsSuccess,
        "corrupt cover rejected");
}

var album = new Album { Status = "published", CoverPath = "/existing.png", CreatedAt = DateTime.UtcNow.AddDays(-1) };
var originalCreation = album.CreatedAt;
var input = Release(); input.VisibleFrom = new DateTime(2026, 9, 18, 12, 0, 0, DateTimeKind.Local);
typeof(AlbumsController).GetMethod("ApplyRelease", BindingFlags.NonPublic | BindingFlags.Static)!.Invoke(null, new object[] { album, input });
Check(album.Status == "published" && album.CoverPath == "/existing.png" && album.CreatedAt == originalCreation,
    "editing preserves publication status, existing cover and creation date");
Check(album.VisibleFrom == input.VisibleFrom.Value.ToUniversalTime() && album.VisibleFrom.Value.Kind == DateTimeKind.Utc,
    "local form time converted to UTC");
Check(album.RealeseAt == null && album.PublishedAt == null, "unset dates stay null");

// Translate real controller queries without opening a database connection.
using var db = new QueryOnlyDb();
var current = new TestArtist();
var controller = new AlbumsController(db, null!, current, null!, NullLogger<AlbumsController>.Instance);
var managed = (IQueryable<Album>)typeof(AlbumsController).GetMethod("ManagedAlbums", BindingFlags.NonPublic | BindingFlags.Instance)!.Invoke(controller, null)!;
var sql = managed.ToQueryString();
Check(sql.Contains("album_artists") && sql.Contains(current.Id.ToString()) && sql.Contains("EXISTS"),
    "release access query is scoped to selected artist");
var tracks = (IQueryable<Track>)typeof(AlbumsController).GetMethod("AvailableTracks", BindingFlags.NonPublic | BindingFlags.Instance)!.Invoke(controller, null)!;
sql = tracks.Where(t => t.Title.ToLower().Contains("test") || t.Slug.ToLower().Contains("test")).ToQueryString();
Check(sql.Contains("published") && sql.Contains("track_artists") && sql.Contains("LIKE"),
    "track search and availability filter translate to PostgreSQL");
Console.WriteLine($"All {passed} regression checks passed. No database connections or writes performed.");

sealed class TestArtist : ICurrentArtist { public Guid Id { get; } = Guid.Parse("11111111-1111-1111-1111-111111111111"); }
sealed class QueryOnlyDb : OnGakiDbContext
{
    protected override void OnConfiguring(DbContextOptionsBuilder options) =>
        options.UseNpgsql("Host=127.0.0.1;Database=query_only;Username=unused;Password=unused");
}
