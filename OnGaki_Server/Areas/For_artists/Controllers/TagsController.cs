using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using OnGaki_Server.Areas.For_artists.ViewModel;
using OnGaki_Server.Context;
using OnGaki_Server.Infrastructure.Persistence;
using OnGaki_Server.Infrastructure.Security.ArtistAccess;

namespace OnGaki_Server.Areas.For_artists.Controllers;

[Area("For_artists")]
[Authorize(Policy = ArtistPolicies.EditReleases)]
public class TagsController : Controller
{
    private readonly OnGakiDbContext _db;
    private readonly ICurrentArtist _currentArtist;
    private readonly ILogger<TagsController> _logger;

    public TagsController(
        OnGakiDbContext db,
        ICurrentArtist currentArtist,
        ILogger<TagsController> logger)
    {
        _db = db;
        _currentArtist = currentArtist;
        _logger = logger;
    }

    private Task<bool> CanReturnToTrack(Guid? trackId) => trackId.HasValue
        ? _db.Tracks.AnyAsync(t => t.Id == trackId.Value && t.TrackArtists.Any(a => a.ArtistId == _currentArtist.Id))
        : Task.FromResult(true);

    [HttpGet]
    public async Task<IActionResult> Index(string? search, string? tagType)
    {
        ViewData["Search"] = search?.Trim();
        tagType = tagType?.Trim();
        ViewData["TagType"] = tagType;
        ViewData["TagTypes"] = await _db.Tags.AsNoTracking()
            .Select(t => t.TagType)
            .Distinct()
            .OrderBy(t => t)
            .ToListAsync();
        var query = _db.Tags.AsNoTracking();
        if (!string.IsNullOrWhiteSpace(search))
        {
            var term = search.Trim().ToLower();
            query = query.Where(x => x.Name.ToLower().Contains(term) || x.Slug.ToLower().Contains(term));
        }
        if (!string.IsNullOrWhiteSpace(tagType))
        {
            query = query.Where(t => t.TagType == tagType);
        }
        return View(await query.OrderBy(x => x.TagType).ThenBy(x => x.Name).ThenBy(x => x.Id).ToListAsync());
    }

    [HttpGet]
    public async Task<IActionResult> Create(Guid? trackId)
    {
        if (!await CanReturnToTrack(trackId))
        {
            return NotFound();
        }
        return View(new TagCreateViewModel
        {
            TrackId = trackId
        });
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Create(TagCreateViewModel model)
    {
        if (!await CanReturnToTrack(model.TrackId))
        {
            return NotFound();
        }
        if (!ModelState.IsValid)
        {
            return View(model);
        }

        if (await _db.Tags.AnyAsync(t => t.Name == model.Name.Trim() || t.Slug == model.Slug))
        {
            ModelState.AddModelError(string.Empty, "A tag with this name or slug already exists.");
        }

        if (!ModelState.IsValid)
        {
            return View(model);
        }
        _db.Tags.Add(new Tag
        {
            Id = Guid.NewGuid(),
            Name = model.Name.Trim(),
            Slug = model.Slug,
            TagType = "custom",
            CreatedAt = DateTime.UtcNow
        });
        try
        {
            await _db.SaveChangesAsync();
        }
        catch (DbUpdateException ex)
        {
            _logger.LogWarning(ex, "Could not create tag");
            ModelState.AddModelError(string.Empty, "The tag could not be created. Check for duplicates and try again.");
            return View(model);
        }
        TempData["TrackSuccess"] = "Tag created. You can now select it for your track.";
        if (model.TrackId.HasValue)
        {
            return RedirectToAction("Edit", "Tracks", new
            {
                area = "For_artists",
                id = model.TrackId.Value,
                tagSearch = model.Slug,
                artistId = _currentArtist.Id
            });
        }

        return RedirectToAction(nameof(Index), new
        {
            area = "For_artists",
            artistId = _currentArtist.Id
        });
    }
}
