using System.ComponentModel.DataAnnotations;
using System.Reflection;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Mvc;
using OnGaki_Server.Areas.For_artists.Controllers;
using OnGaki_Server.Areas.For_artists.ViewModel;
using OnGaki_Server.Helper;
using OnGaki_Server.Infrastructure.Security.ArtistAccess;
using SixLabors.ImageSharp;
using SixLabors.ImageSharp.PixelFormats;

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
bool Valid(object model)
{
    return Validator.TryValidateObject(model, new ValidationContext(model), new List<ValidationResult>(), true);
}
async Task<IFormFile> Picture(int width, int height)
{
    using var image = new Image<Rgba32>(width, height);
    var stream = new MemoryStream();
    await image.SaveAsPngAsync(stream);
    stream.Position = 0;
    return new FormFile(stream, 0, stream.Length, "Image", "image.png");
}
async Task<bool> Accepted(IFormFile file, int? width = null, int? height = null)
{
    try
    {
        var bytes = await ArtistImageUpload.PrepareAsync(file, width, height);
        using var decoded = Image.Load(bytes);
        return decoded.Width > 0 && decoded.Height > 0;
    }
    catch (InvalidDataException)
    {
        return false;
    }
}
Check(await Accepted(await Picture(100, 100), 1, 1), "square avatar is accepted and output decodes");
Check(!await Accepted(await Picture(101, 100), 1, 1), "near-square avatar rejected");
Check(await Accepted(await Picture(160, 90), 16, 9), "16:9 header accepted");
Check(!await Accepted(await Picture(160, 91), 16, 9), "near-16:9 header rejected");
Check(!await Accepted(await Picture(90, 160), 16, 9), "portrait header rejected");
Check(await Accepted(await Picture(73, 111)), "gallery accepts arbitrary aspect ratios");
Check(!await Accepted(await Picture(5001, 1)), "oversized dimensions rejected");
Check(!await Accepted(new FormFile(new MemoryStream([1, 2, 3]), 0, 3, "Image", "fake.png")), "corrupt image rejected");
Check(!await Accepted(new FormFile(new MemoryStream(), 0, 0, "Image", "empty.jpg")), "empty image rejected");
Check(!await Accepted(new FormFile(new MemoryStream(), 0, ArtistImageUpload.MaxBytes + 1, "Image", "big.jpg")), "file size limit enforced");
Check(!await Accepted(new FormFile(new MemoryStream([1]), 0, 1, "Image", "image.svg")), "unsupported extension rejected");
Check(Valid(new ArtistProfileInput { Slug = "example-artist" }), "profile can be saved without replacing images");
Check(!Valid(new ArtistProfileInput { Slug = "bad slug" }), "invalid slug rejected");
Check(!Valid(new ArtistProfileInput { Slug = new string('x', 221) }), "slug database length enforced");
Check(!Valid(new ArtistGalleryInput()), "gallery requires image");
Check(!Valid(new ArtistSocialInput { Platform = "YouTube", Url = "not-a-url" }), "invalid social URL rejected");
Check(!Valid(new ArtistSocialInput { Platform = "YouTube", Url = "https://example.com", Position = -1 }), "negative social position rejected");
var controller = new ArtistsController(null!, null!, null!, null!);
var prepare = typeof(ArtistsController).GetMethod("PrepareImage", BindingFlags.Instance | BindingFlags.NonPublic)!;
await (Task<byte[]?>)prepare.Invoke(controller, [await Picture(160, 90), "Profile.Avatar", 1, 1])!;
Check(!controller.ModelState.IsValid && controller.ModelState.ContainsKey("Profile.Avatar"), "invalid aspect ratio becomes field validation error rather than unhandled exception");
var actions = typeof(ArtistsController).GetMethods().Where(m =>
    m.Name is "Edit" or "AddGalleryImage" or "SaveSocialLink" or "RemoveSocialLink").ToList();
Check(actions.All(m => m.GetCustomAttribute<AuthorizeAttribute>()?.Policy == ArtistPolicies.EditProfile), "all profile actions require EditProfile permission");
Check(actions.Where(m => m.GetCustomAttribute<HttpPostAttribute>() != null)
    .All(m => m.GetCustomAttribute<ValidateAntiForgeryTokenAttribute>() != null), "all profile mutations require anti-forgery validation");
Console.WriteLine($"All {passed} artist checks passed. No database connections or writes performed.");
