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
public class ContributorsController : Controller
{
    private readonly OnGakiDbContext _db;
    private readonly ICurrentArtist _currentArtist;
    private readonly ILogger<ContributorsController> _logger;

    public ContributorsController(
        OnGakiDbContext db,
        ICurrentArtist currentArtist,
        ILogger<ContributorsController> logger)
    {
        _db = db;
        _currentArtist = currentArtist;
        _logger = logger;
    }

    private Task<bool> CanReturnToTrack(Guid? trackId) => trackId.HasValue
        ? _db.Tracks.AnyAsync(t => t.Id == trackId.Value && t.TrackArtists.Any(a => a.ArtistId == _currentArtist.Id))
        : Task.FromResult(true);

    [HttpGet]
    public async Task<IActionResult> Index(string? search)
    {
        ViewData["Search"] = search?.Trim();
        if (string.IsNullOrWhiteSpace(search))
        {
            return View(new List<Contributor>());
        }

        var term = search.Trim().ToLower();
        var contributors = await _db.Contributors.AsNoTracking()
            .Where(c => c.Name.ToLower().Contains(term))
            .OrderBy(c => c.Name)
            .ThenBy(c => c.Id)
            .Take(50)
            .ToListAsync();
        return View(contributors);
    }

    [HttpGet]
    public async Task<IActionResult> Create(Guid? trackId)
    {
        if (!await CanReturnToTrack(trackId))
        {
            return NotFound();
        }
        return View(new ContributorCreateViewModel
        {
            TrackId = trackId
        });
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Create(ContributorCreateViewModel model)
    {
        if (!await CanReturnToTrack(model.TrackId))
        {
            return NotFound();
        }
        if (!ModelState.IsValid)
        {
            return View(model);
        }
        _db.Contributors.Add(new Contributor
        {
            Id = Guid.NewGuid(),
            Name = model.Name.Trim(),
            CreatedAt = DateTime.UtcNow
        });
        try
        {
            await _db.SaveChangesAsync();
        }
        catch (DbUpdateException ex)
        {
            _logger.LogWarning(ex, "Could not create contributor");
            ModelState.AddModelError(string.Empty, "The contributor could not be created. Check for duplicates and try again.");
            return View(model);
        }
        TempData["TrackSuccess"] = "Contributor created. You can now select it for your track.";
        if (model.TrackId.HasValue)
        {
            return RedirectToAction("Edit", "Tracks", new
            {
                area = "For_artists",
                id = model.TrackId.Value,
                contributorSearch = model.Name.Trim(),
                artistId = _currentArtist.Id
            });
        }

        return RedirectToAction(nameof(Index), new
        {
            search = model.Name.Trim(),
            area = "For_artists",
            artistId = _currentArtist.Id
        });
    }
}
