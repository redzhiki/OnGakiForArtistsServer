using System.ComponentModel.DataAnnotations;
using System.Reflection;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Logging.Abstractions;
using OnGaki_Server.Areas.For_artists.Controllers;
using OnGaki_Server.Areas.For_artists.ViewModel;
using OnGaki_Server.Context;
using OnGaki_Server.Helper;
using OnGaki_Server.Infrastructure.Persistence;
using OnGaki_Server.Infrastructure.Security.ArtistAccess;

var passed = 0;
void Check(bool condition, string name)
{
    if (!condition)
    {
        throw new Exception("FAIL: " + name);
    }
    passed++;
    Console.WriteLine("PASS: " + name);
}
IFormFile File(byte[] bytes, string name, long? declaredSize = null)
{
    return new FormFile(new MemoryStream(bytes), 0, declaredSize ?? bytes.Length, "Audio", name);
}
bool Valid(object model)
{
    return Validator.TryValidateObject(model, new ValidationContext(model), new List<ValidationResult>(), true);
}
var mp3 = new byte[100];
mp3[0] = 0xff;
mp3[1] = 0xfb;
mp3[2] = 0x90;
Check(await AudioUploadValidator.ValidateAsync(File(mp3, "audio.MP3")) == null, "MP3 header and uppercase extension accepted");
var tagged = new byte[110];
"ID3"u8.CopyTo(tagged);
tagged[3] = 4;
mp3.CopyTo(tagged, 10);
Check(await AudioUploadValidator.ValidateAsync(File(tagged, "audio.mp3")) == null, "ID3 metadata before MP3 frames accepted");
var tagOnly = tagged.ToArray();
Array.Clear(tagOnly, 10, 100);
Check(await AudioUploadValidator.ValidateAsync(File(tagOnly, "audio.mp3")) != null, "ID3 without MPEG frames rejected");
var flac = new byte[100];
"fLaC"u8.CopyTo(flac);
flac[4] = 0x80;
flac[7] = 34;
flac[18] = 0x0a;
flac[19] = 0xc4;
flac[20] = 0x40;
Check(await AudioUploadValidator.ValidateAsync(File(flac, "audio.flac")) == null, "FLAC STREAMINFO header accepted");
Check(await AudioUploadValidator.ValidateAsync(File(flac[..42], "audio.flac")) != null, "FLAC metadata without audio rejected");
Check(await AudioUploadValidator.ValidateAsync(File(flac, "audio.mp3")) != null, "extension and container mismatch rejected");
Check(await AudioUploadValidator.ValidateAsync(File(mp3, "audio.wav")) != null, "unsupported extension rejected");
Check(await AudioUploadValidator.ValidateAsync(File([], "audio.mp3")) != null, "empty upload rejected");
Check(await AudioUploadValidator.ValidateAsync(File(mp3, "audio.mp3", AudioUploadValidator.MaxBytes + 1)) != null, "oversized upload rejected before reading");
Check(await AudioUploadValidator.ValidateAsync(File(new byte[100], "audio.mp3")) != null, "invalid audio header rejected");
var model = new TrackCreateViewModel
{
    Title = "Test",
    Slug = "test-track",
    Audio = File(mp3, "audio.mp3")
};
Check(Valid(model), "release date remains optional");
model.Audio = null;
Check(!Valid(model), "audio is required");
model.Audio = File(mp3, "audio.mp3");
model.Slug = "invalid slug";
Check(!Valid(model), "invalid track slug rejected");
Check(!Valid(new ContributorCreateViewModel { Name = "   " }), "blank contributor name rejected");
Check(!Valid(new TagCreateViewModel { Name = "Tag", Slug = new string('x', 101) }), "tag slug database limit enforced");

using var db = new QueryOnlyDb();
var current = new TestArtist();
var controller = new TracksController(db, current, null!, null!, NullLogger<TracksController>.Instance);
var managed = (IQueryable<Track>)typeof(TracksController)
    .GetMethod("ManagedTracks", BindingFlags.Instance | BindingFlags.NonPublic)!
    .Invoke(controller, null)!;
var sql = managed.ToQueryString();
Check(sql.Contains("track_artists") && sql.Contains(current.Id.ToString()) && sql.Contains("EXISTS"),
    "track access query is scoped to selected artist");
sql = managed.Where(t => t.Title.ToLower().Contains("test") || t.Slug.ToLower().Contains("test")).ToQueryString();
Check(sql.Contains("LIKE") && sql.Contains("title") && sql.Contains("slug"), "track title and slug search translates to PostgreSQL");
foreach (var type in new[] { typeof(TracksController), typeof(ContributorsController), typeof(TagsController) })
{
    Check(type.GetCustomAttribute<AuthorizeAttribute>()?.Policy == ArtistPolicies.EditReleases,
        type.Name + " requires artist edit permission");
    var posts = type.GetMethods().Where(m => m.GetCustomAttribute<HttpPostAttribute>() != null);
    Check(posts.All(m => m.GetCustomAttribute<ValidateAntiForgeryTokenAttribute>() != null),
        type.Name + " mutations require anti-forgery validation");
}
Console.WriteLine($"All {passed} checks passed. No database connections or writes performed.");

sealed class TestArtist : ICurrentArtist
{
    public Guid Id { get; } = Guid.Parse("11111111-1111-1111-1111-111111111111");
}
sealed class QueryOnlyDb : OnGakiDbContext
{
    protected override void OnConfiguring(DbContextOptionsBuilder options)
    {
        options.UseNpgsql("Host=127.0.0.1;Database=query_only;Username=unused;Password=unused");
    }
}
