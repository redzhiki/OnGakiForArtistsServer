using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using Npgsql;
using OnGaki_Server.Areas.For_artists.ViewModel;
using OnGaki_Server.Context;
using OnGaki_Server.Helper;
using OnGaki_Server.Infrastructure.Persistence;
using OnGaki_Server.Infrastructure.Security.ArtistAccess;

namespace OnGaki_Server.Areas.For_artists.Controllers;

[Area("For_artists")]
[Authorize(Policy = ArtistPolicies.EditReleases)]
public class TracksController(OnGakiDbContext db, ICurrentArtist currentArtist,
    ICurrentUser currentUser, IWebHostEnvironment env, ILogger<TracksController> logger) : Controller
{
    private IQueryable<Track> ManagedTracks() => db.Tracks.Where(t =>
        t.TrackArtists.Any(a => a.ArtistId == currentArtist.Id));

    [HttpGet]
    public async Task<IActionResult> Index(string? search)
    {
        search = search?.Trim();
        ViewData["Search"] = search;
        var query = ManagedTracks().AsNoTracking();
        if (!string.IsNullOrWhiteSpace(search))
        {
            var term = search.ToLower();
            query = query.Where(t => t.Title.ToLower().Contains(term) || t.Slug.ToLower().Contains(term));
        }
        return View(await query.OrderByDescending(t => t.UpdatedAt).ThenBy(t => t.Id).ToListAsync());
    }

    [HttpGet]
    public IActionResult Create() => View(new TrackCreateViewModel());

    [HttpPost, ValidateAntiForgeryToken]
    [RequestSizeLimit(AudioUploadValidator.MaxBytes + 1024 * 1024)]
    [RequestFormLimits(MultipartBodyLengthLimit = AudioUploadValidator.MaxBytes + 1024 * 1024)]
    public async Task<IActionResult> Create(TrackCreateViewModel model)
    {
        if (!ModelState.IsValid) return View(model);
        if (await db.Tracks.AnyAsync(t => t.Slug == model.Slug))
            ModelState.AddModelError(nameof(model.Slug), "This slug is already in use.");
        var audioError = await AudioUploadValidator.ValidateAsync(model.Audio!, HttpContext.RequestAborted);
        if (audioError != null) ModelState.AddModelError(nameof(model.Audio), audioError);
        if (!ModelState.IsValid) return View(model);

        var id = Guid.NewGuid();
        var extension = Path.GetExtension(model.Audio!.FileName).ToLowerInvariant();
        var relativePath = $"App_Data/tracks/{id:N}/audio{extension}";
        var path = Path.Combine(env.ContentRootPath, relativePath);
        var now = DateTime.UtcNow;
        var track = new Track
        {
            Id = id, Title = model.Title.Trim(), Slug = model.Slug, Status = "draft",
            IsExlicit = model.IsExplicit, RealeseAt = model.ReleaseAt?.ToUniversalTime(),
            AudioPath = relativePath, CreatedByUserId = currentUser.Id, CreatedAt = now, UpdatedAt = now,
            TrackSource = new TrackSource
            {
                SourceType = "direct_upload", SourceName = "OnGaki", DistributorName = "OnGaki For artists",
                UploadedByUserId = currentUser.Id, CreatedAt = now
            }
        };
        track.TrackArtists.Add(new TrackArtist { ArtistId = currentArtist.Id, ArtistRole = "primary", Position = 1 });
        try
        {
            Directory.CreateDirectory(Path.GetDirectoryName(path)!);
            await using (var output = new FileStream(path, FileMode.CreateNew, FileAccess.Write, FileShare.None, 81920, true))
                await model.Audio.CopyToAsync(output, HttpContext.RequestAborted);
            db.Tracks.Add(track);
            await db.SaveChangesAsync();
        }
        catch (Exception ex) when (ex is DbUpdateException or IOException or UnauthorizedAccessException or OperationCanceledException)
        {
            try { System.IO.File.Delete(path); }
            catch (Exception cleanup) when (cleanup is IOException or UnauthorizedAccessException)
            { logger.LogWarning(cleanup, "Could not remove unused audio {Path}", path); }
            logger.LogError(ex, "Could not create track {TrackId}", id);
            if (ex is DbUpdateException { InnerException: PostgresException { SqlState: PostgresErrorCodes.UniqueViolation, ConstraintName: "tracks_slug_key" } })
                ModelState.AddModelError(nameof(model.Slug), "This slug is already in use.");
            else ModelState.AddModelError(string.Empty, "The track could not be saved. Select the audio file again and retry.");
            return View(model);
        }
        TempData["TrackSuccess"] = "Track created. You can now add artists, contributors and tags.";
        return ManageRedirect(id);
    }

    [HttpGet]
    public async Task<IActionResult> Edit(Guid id, string? search)
    {
        var track = await ManagedTracks().AsNoTracking()
            .Include(t => t.TrackSource)
            .Include(t => t.TrackArtists).ThenInclude(a => a.Artist)
            .Include(t => t.TrackContributors).ThenInclude(c => c.Contributor)
            .Include(t => t.TrackTags).ThenInclude(t => t.Tag)
            .AsSplitQuery().FirstOrDefaultAsync(t => t.Id == id);
        if (track == null) return NotFound();
        var model = new TrackManageViewModel
        {
            Track = track, ArtistId = currentArtist.Id, Search = search?.Trim(),
            Contributors = await db.Contributors.AsNoTracking().OrderBy(c => c.Name).ToListAsync(),
            Tags = await db.Tags.AsNoTracking().Where(tag => !tag.TrackTags.Any(t => t.TrackId == id)).OrderBy(t => t.Name).ToListAsync()
        };
        if (!string.IsNullOrWhiteSpace(model.Search))
        {
            var term = model.Search.ToLower();
            model.Artists = await db.Artists.AsNoTracking()
                .Where(a => a.Name.ToLower().Contains(term) || a.Slug.ToLower().Contains(term))
                .OrderBy(a => a.Name).ThenBy(a => a.Id).Take(20).ToListAsync();
        }
        return View(model);
    }

    [HttpGet]
    public async Task<IActionResult> Audio(Guid id)
    {
        var track = await ManagedTracks().AsNoTracking().FirstOrDefaultAsync(t => t.Id == id);
        if (track == null) return NotFound();
        var root = Path.GetFullPath(Path.Combine(env.ContentRootPath, "App_Data", "tracks")) + Path.DirectorySeparatorChar;
        var path = Path.GetFullPath(Path.Combine(env.ContentRootPath, track.AudioPath));
        var ext = Path.GetExtension(path).ToLowerInvariant();
        if (!path.StartsWith(root, StringComparison.Ordinal) || ext is not (".mp3" or ".flac") || !System.IO.File.Exists(path))
            return NotFound();
        return PhysicalFile(path, ext == ".mp3" ? "audio/mpeg" : "audio/flac", enableRangeProcessing: true);
    }

    [HttpPost, ValidateAntiForgeryToken]
    public async Task<IActionResult> AddArtist(Guid id, Guid selectedArtistId, string artistRole, int position)
    {
        if (!await ManagedTracks().AnyAsync(t => t.Id == id)) return NotFound();
        if (!ModelState.IsValid || position < 1 || artistRole is not ("primary" or "featured" or "producer"))
            return Error(id, "Choose a valid artist role and a positive position.");
        if (!await db.Artists.AnyAsync(a => a.Id == selectedArtistId)) return Error(id, "Artist not found.");
        if (await db.TrackArtists.AnyAsync(a => a.TrackId == id && a.ArtistId == selectedArtistId && a.ArtistRole == artistRole))
            return Error(id, "This artist already has that role on the track.");
        db.TrackArtists.Add(new TrackArtist { TrackId = id, ArtistId = selectedArtistId, ArtistRole = artistRole, Position = position });
        return await SaveRelationship(id, "Artist added.");
    }

    [HttpPost, ValidateAntiForgeryToken]
    public async Task<IActionResult> AddContributor(Guid id, Guid contributorId, string contributionRole, int position)
    {
        if (!await ManagedTracks().AnyAsync(t => t.Id == id)) return NotFound();
        contributionRole = contributionRole?.Trim() ?? string.Empty;
        if (!ModelState.IsValid || position < 1 || contributionRole.Length is < 1 or > 50)
            return Error(id, "Enter a contribution role (up to 50 characters) and a positive position.");
        if (!await db.Contributors.AnyAsync(c => c.Id == contributorId)) return Error(id, "Contributor not found.");
        if (await db.TrackContributors.AnyAsync(c => c.TrackId == id && c.ContributorId == contributorId && c.ContributionRole == contributionRole))
            return Error(id, "This contributor already has that role on the track.");
        db.TrackContributors.Add(new TrackContributor { TrackId = id, ContributorId = contributorId, ContributionRole = contributionRole, Position = position });
        return await SaveRelationship(id, "Contributor added.");
    }

    [HttpPost, ValidateAntiForgeryToken]
    public async Task<IActionResult> AddTag(Guid id, Guid tagId)
    {
        if (!await ManagedTracks().AnyAsync(t => t.Id == id)) return NotFound();
        if (!ModelState.IsValid || !await db.Tags.AnyAsync(t => t.Id == tagId)) return Error(id, "Select a valid tag.");
        if (await db.TrackTags.AnyAsync(t => t.TrackId == id && t.TagId == tagId)) return Error(id, "This tag is already assigned.");
        db.TrackTags.Add(new TrackTag { TrackId = id, TagId = tagId, AddedByUserId = currentUser.Id, CreatedAt = DateTime.UtcNow });
        return await SaveRelationship(id, "Tag added.");
    }

    private async Task<IActionResult> SaveRelationship(Guid id, string message)
    {
        try
        {
            var track = await ManagedTracks().FirstAsync(t => t.Id == id);
            track.UpdatedAt = DateTime.UtcNow;
            await db.SaveChangesAsync();
            TempData["TrackSuccess"] = message;
        }
        catch (DbUpdateException ex)
        {
            logger.LogWarning(ex, "Could not update track {TrackId}", id);
            TempData["TrackError"] = ex.InnerException is PostgresException { SqlState: PostgresErrorCodes.UniqueViolation }
                ? "This entry has already been added." : "The change could not be saved. Please retry.";
        }
        return ManageRedirect(id);
    }
    private IActionResult Error(Guid id, string message) { TempData["TrackError"] = message; return ManageRedirect(id); }
    private RedirectToActionResult ManageRedirect(Guid id) => RedirectToAction(nameof(Edit), new { area = "For_artists", id, artistId = currentArtist.Id });
}
