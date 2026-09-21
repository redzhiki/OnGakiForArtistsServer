using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using Npgsql;
using OnGaki_Server.Areas.For_artists.ViewModel;
using OnGaki_Server.Helper;
using OnGaki_Server.Infrastructure.Persistence;
using OnGaki_Server.Infrastructure.Security.ArtistAccess;

namespace OnGaki_Server.Areas.For_artists.Controllers;

public partial class ArtistsController
{
    [HttpGet]
    [Authorize(Policy = ArtistPolicies.EditProfile)]
    public async Task<IActionResult> Edit()
    {
        return await ProfileView();
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    [Authorize(Policy = ArtistPolicies.EditProfile)]
    [RequestSizeLimit(12 * 1024 * 1024)]
    public async Task<IActionResult> Edit([Bind(Prefix = "Profile")] ArtistProfileInput input)
    {
        var artist = await _db.Artists.FirstOrDefaultAsync(a => a.Id == _currentArtist.Id);
        if (artist == null)
        {
            return NotFound();
        }
        if (await _db.Artists.AnyAsync(a => a.Id != artist.Id && a.Slug == input.Slug))
        {
            ModelState.AddModelError("Profile.Slug", "This slug is already in use.");
        }
        var avatar = await PrepareImage(input.Avatar, "Profile.Avatar", 1, 1);
        var header = await PrepareImage(input.Header, "Profile.Header");
        if (!ModelState.IsValid)
        {
            return await ProfileView(profile: input);
        }

        var createdFiles = new List<string>();
        try
        {
            if (avatar != null)
            {
                artist.AvatarPath = await StoreImage(avatar, "avatar", createdFiles);
            }
            if (header != null)
            {
                artist.HeaderPath = await StoreImage(header, "header", createdFiles);
            }
            artist.Slug = input.Slug;
            artist.Description = input.Description?.Trim();
            artist.UpdatedAt = DateTime.UtcNow;
            await _db.SaveChangesAsync();
        }
        catch (Exception ex) when (ex is DbUpdateException or IOException or UnauthorizedAccessException)
        {
            CleanupImages(createdFiles);
            _logger.LogError(ex, "Could not update artist {ArtistId}", artist.Id);
            var duplicate = ex is DbUpdateException { InnerException: PostgresException
            {
                SqlState: PostgresErrorCodes.UniqueViolation,
                ConstraintName: "artists_slug_key"
            } };
            ModelState.AddModelError(duplicate ? "Profile.Slug" : string.Empty,
                duplicate ? "This slug is already in use." : "The profile could not be saved. Select the images again and retry.");
            return await ProfileView(profile: input);
        }
        return ProfileRedirect("Profile updated.");
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    [Authorize(Policy = ArtistPolicies.EditProfile)]
    [RequestSizeLimit(6 * 1024 * 1024)]
    public async Task<IActionResult> AddGalleryImage([Bind(Prefix = "Gallery")] ArtistGalleryInput input)
    {
        var artist = await _db.Artists.FirstOrDefaultAsync(a => a.Id == _currentArtist.Id);
        if (artist == null)
        {
            return NotFound();
        }
        var image = await PrepareImage(input.Image, "Gallery.Image");
        if (!ModelState.IsValid)
        {
            return await ProfileView(gallery: input);
        }
        var createdFiles = new List<string>();
        try
        {
            var path = await StoreImage(image!, "gallery", createdFiles);
            _db.ArtistGalleryImages.Add(new ArtistGalleryImage
            {
                Id = Guid.NewGuid(),
                ArtistId = artist.Id,
                ImagePath = path,
                Title = input.Title?.Trim(),
                Description = input.Description?.Trim(),
                Position = input.Position,
                CreatedAt = DateTime.UtcNow
            });
            artist.UpdatedAt = DateTime.UtcNow;
            await _db.SaveChangesAsync();
        }
        catch (Exception ex) when (ex is DbUpdateException or IOException or UnauthorizedAccessException)
        {
            CleanupImages(createdFiles);
            _logger.LogError(ex, "Could not add gallery image for {ArtistId}", artist.Id);
            ModelState.AddModelError(string.Empty, "The image could not be saved. Select it again and retry.");
            return await ProfileView(gallery: input);
        }
        return ProfileRedirect("Gallery image added.");
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    [Authorize(Policy = ArtistPolicies.EditProfile)]
    public async Task<IActionResult> SaveSocialLink([Bind(Prefix = "Social")] ArtistSocialInput input)
    {
        var artist = await _db.Artists.FirstOrDefaultAsync(a => a.Id == _currentArtist.Id);
        if (artist == null)
        {
            return NotFound();
        }
        if (!Uri.TryCreate(input.Url, UriKind.Absolute, out var uri) ||
            uri.Scheme is not ("https" or "http") || string.IsNullOrEmpty(uri.Host))
        {
            ModelState.AddModelError("Social.Url", "Enter a full HTTP or HTTPS URL.");
        }
        ArtistSocialLink? link = null;
        if (input.Id.HasValue)
        {
            link = await _db.ArtistSocialLinks.FirstOrDefaultAsync(x =>
                x.Id == input.Id.Value && x.ArtistId == artist.Id);
            if (link == null)
            {
                return NotFound();
            }
        }
        if (!ModelState.IsValid)
        {
            return await ProfileView(social: input);
        }
        if (link == null)
        {
            link = new ArtistSocialLink
            {
                Id = Guid.NewGuid(),
                ArtistId = artist.Id,
                CreatedAt = DateTime.UtcNow
            };
            _db.ArtistSocialLinks.Add(link);
        }
        link.Platform = input.Platform.Trim();
        link.Url = uri!.AbsoluteUri;
        link.Position = input.Position;
        artist.UpdatedAt = DateTime.UtcNow;
        try
        {
            await _db.SaveChangesAsync();
        }
        catch (DbUpdateException ex)
        {
            _logger.LogWarning(ex, "Could not save social link for {ArtistId}", artist.Id);
            ModelState.AddModelError(string.Empty, "The link could not be saved. Please retry.");
            return await ProfileView(social: input);
        }
        return ProfileRedirect("Social link saved.");
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    [Authorize(Policy = ArtistPolicies.EditProfile)]
    public async Task<IActionResult> RemoveSocialLink(Guid linkId)
    {
        var link = await _db.ArtistSocialLinks.Include(x => x.Artist)
            .FirstOrDefaultAsync(x => x.Id == linkId && x.ArtistId == _currentArtist.Id);
        if (link == null)
        {
            return NotFound();
        }
        link.Artist.UpdatedAt = DateTime.UtcNow;
        _db.ArtistSocialLinks.Remove(link);
        try
        {
            await _db.SaveChangesAsync();
        }
        catch (DbUpdateException ex)
        {
            _logger.LogWarning(ex, "Could not remove social link {LinkId}", linkId);
            ModelState.AddModelError(string.Empty, "The link could not be removed. Please retry.");
            return await ProfileView();
        }
        return ProfileRedirect("Social link removed.");
    }

    private async Task<IActionResult> ProfileView(
        ArtistProfileInput? profile = null,
        ArtistGalleryInput? gallery = null,
        ArtistSocialInput? social = null)
    {
        var artist = await _db.Artists.AsNoTracking()
            .Include(a => a.ArtistGalleryImages)
            .Include(a => a.ArtistSocialLinks)
            .AsSplitQuery()
            .FirstOrDefaultAsync(a => a.Id == _currentArtist.Id);
        if (artist == null)
        {
            return NotFound();
        }
        return View("Edit", new ArtistProfileViewModel
        {
            ArtistId = artist.Id,
            Name = artist.Name,
            AvatarPath = artist.AvatarPath,
            HeaderPath = artist.HeaderPath,
            Profile = profile ?? new ArtistProfileInput
            {
                Slug = artist.Slug,
                Description = artist.Description
            },
            Gallery = gallery ?? new ArtistGalleryInput(),
            Social = social ?? new ArtistSocialInput(),
            GalleryImages = artist.ArtistGalleryImages.OrderBy(x => x.Position).ThenBy(x => x.Id).ToList(),
            SocialLinks = artist.ArtistSocialLinks.OrderBy(x => x.Position).ThenBy(x => x.Id).ToList()
        });
    }

    private async Task<byte[]?> PrepareImage(IFormFile? file, string key, int? width = null, int? height = null)
    {
        if (file == null)
        {
            return null;
        }
        try
        {
            return await ArtistImageUpload.PrepareAsync(file, width, height);
        }
        catch (Exception ex) when (ex is InvalidDataException or IOException)
        {
            ModelState.AddModelError(key, ex is InvalidDataException ? ex.Message : "Could not read the uploaded image.");
            return null;
        }
    }

    private async Task<string> StoreImage(byte[] image, string kind, List<string> createdFiles)
    {
        var webRoot = _env.WebRootPath ?? Path.Combine(_env.ContentRootPath, "wwwroot");
        var fileName = $"{kind}-{Guid.NewGuid():N}.png";
        var folder = Path.Combine(webRoot, "uploads", "artists", _currentArtist.Id.ToString());
        Directory.CreateDirectory(folder);
        var path = Path.Combine(folder, fileName);
        createdFiles.Add(path);
        await System.IO.File.WriteAllBytesAsync(path, image);
        return $"/uploads/artists/{_currentArtist.Id}/{fileName}";
    }

    private void CleanupImages(IEnumerable<string> paths)
    {
        foreach (var path in paths)
        {
            try
            {
                System.IO.File.Delete(path);
            }
            catch (Exception ex) when (ex is IOException or UnauthorizedAccessException)
            {
                _logger.LogWarning(ex, "Could not clean up unused image {Path}", path);
            }
        }
    }

    private IActionResult ProfileRedirect(string message)
    {
        TempData["ProfileSuccess"] = message;
        return RedirectToAction(nameof(Edit), new { artistId = _currentArtist.Id });
    }
}
