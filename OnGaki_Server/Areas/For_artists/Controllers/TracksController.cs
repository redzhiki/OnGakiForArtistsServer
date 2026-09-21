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
public class TracksController : Controller
{
    private readonly OnGakiDbContext _db;
    private readonly ICurrentArtist _currentArtist;
    private readonly ICurrentUser _currentUser;
    private readonly IWebHostEnvironment _env;
    private readonly ILogger<TracksController> _logger;

    public TracksController(
        OnGakiDbContext db,
        ICurrentArtist currentArtist,
        ICurrentUser currentUser,
        IWebHostEnvironment env,
        ILogger<TracksController> logger)
    {
        _db = db;
        _currentArtist = currentArtist;
        _currentUser = currentUser;
        _env = env;
        _logger = logger;
    }

    private IQueryable<Track> ManagedTracks() => _db.Tracks.Where(t =>
        t.TrackArtists.Any(a => a.ArtistId == _currentArtist.Id));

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

    [HttpPost]
    [ValidateAntiForgeryToken]
    [RequestSizeLimit(AudioUploadValidator.MaxBytes + 1024 * 1024)]
    [RequestFormLimits(MultipartBodyLengthLimit = AudioUploadValidator.MaxBytes + 1024 * 1024)]
    public async Task<IActionResult> Create(TrackCreateViewModel model)
    {
        if (!ModelState.IsValid)
        {
            return View(model);
        }
        if (await _db.Tracks.AnyAsync(t => t.Slug == model.Slug))
        {
            ModelState.AddModelError(nameof(model.Slug), "This slug is already in use.");
        }
        var audioError = await AudioUploadValidator.ValidateAsync(model.Audio!, HttpContext.RequestAborted);
        if (audioError != null)
        {
            ModelState.AddModelError(nameof(model.Audio), audioError);
        }
        if (!ModelState.IsValid)
        {
            return View(model);
        }

        var id = Guid.NewGuid();
        var extension = Path.GetExtension(model.Audio!.FileName).ToLowerInvariant();
        var relativePath = $"/uploads/tracks/{id:N}/audio{extension}";
        var webRoot = _env.WebRootPath ?? Path.Combine(_env.ContentRootPath, "wwwroot");
        var path = Path.Combine(webRoot, "uploads", "tracks", id.ToString("N"), $"audio{extension}");
        var now = DateTime.UtcNow;
        var member = await _db.ArtistMembers.FirstOrDefaultAsync(u => u.UserId == _currentUser.Id && u.ArtistId == _currentArtist.Id);
        string sourceType = "uploaded_by_artist";
        TimeSpan? duration;
        if (member != null)
        {
            switch (member.MemberRole)
            {
                case "owner":
                    sourceType = "uploaded_by_artist";
                    break;
                case "distributor":
                    sourceType = "uploaded_by_distributor";
                    break;
            }

        }


        var track = new Track
        {
            Id = id,
            Title = model.Title.Trim(),
            Slug = model.Slug,
            Status = "draft",
            IsExlicit = model.IsExplicit,
            RealeseAt = model.ReleaseAt?.ToUniversalTime(),
            AudioPath = relativePath,
            DurationMs = null,
            CreatedByUserId = _currentUser.Id,
            CreatedAt = now,
            UpdatedAt = now,
            TrackSource = new TrackSource
            {
                SourceType = sourceType,
                SourceName = "OnGaki",
                DistributorName = "OnGaki For artists",
                UploadedByUserId = _currentUser.Id,
                CreatedAt = now
            }
        };
        track.TrackArtists.Add(new TrackArtist
        {
            ArtistId = _currentArtist.Id,
            ArtistRole = "primary",
            Position = 1
        });
        try
        {
            Directory.CreateDirectory(Path.GetDirectoryName(path)!);
            await using (var output = new FileStream(path, FileMode.CreateNew, FileAccess.Write, FileShare.None, 81920, true))
            {
                await model.Audio.CopyToAsync(output, HttpContext.RequestAborted);
            }

            using (var tFile = TagLib.File.Create(path))
            {
                duration = tFile.Properties.Duration;
            }

            track.DurationMs = duration.HasValue ? (int?)duration.Value.TotalMilliseconds : null;

            _db.Tracks.Add(track);
            await _db.SaveChangesAsync();
        }
        catch (Exception ex) when (ex is DbUpdateException or IOException or UnauthorizedAccessException or OperationCanceledException)
        {
            try
            {
                System.IO.File.Delete(path);
            }
            catch (Exception cleanup) when (cleanup is IOException or UnauthorizedAccessException)
            {
                _logger.LogWarning(cleanup, "Could not remove unused audio {Path}", path);
            }
            _logger.LogError(ex, "Could not create track {TrackId}", id);
            if (ex is DbUpdateException { InnerException: PostgresException { SqlState: PostgresErrorCodes.UniqueViolation, ConstraintName: "tracks_slug_key" } })
            {
                ModelState.AddModelError(nameof(model.Slug), "This slug is already in use.");
            }
            else
            {
                ModelState.AddModelError(string.Empty, "The track could not be saved. Select the audio file again and retry.");
            }
            return View(model);
        }
        TempData["TrackSuccess"] = "Track created. You can now add artists, contributors and tags.";
        return ManageRedirect(id);
    }

    [HttpGet]
    public async Task<IActionResult> Edit(
        Guid id,
        string? search,
        string? contributorSearch,
        string? tagSearch,
        string? tagType)
    {
        var track = await ManagedTracks().AsNoTracking()
            .Include(t => t.TrackSource)
            .Include(t => t.TrackArtists).ThenInclude(a => a.Artist)
            .Include(t => t.TrackContributors).ThenInclude(c => c.Contributor)
            .Include(t => t.TrackTags).ThenInclude(t => t.Tag)
            .AsSplitQuery().FirstOrDefaultAsync(t => t.Id == id);
        if (track == null)
        {
            return NotFound();
        }
        var model = new TrackManageViewModel
        {
            Track = track,
            ArtistId = _currentArtist.Id,
            Search = search?.Trim(),
            ContributorSearch = contributorSearch?.Trim(),
            TagSearch = tagSearch?.Trim(),
            TagType = tagType?.Trim(),
            TagTypes = await _db.Tags.AsNoTracking()
                .Select(t => t.TagType)
                .Distinct()
                .OrderBy(t => t)
                .ToListAsync()
        };
        if (!string.IsNullOrWhiteSpace(model.Search))
        {
            var term = model.Search.ToLower();
            model.Artists = await _db.Artists.AsNoTracking()
                .Where(a => a.Name.ToLower().Contains(term) || a.Slug.ToLower().Contains(term))
                .OrderBy(a => a.Name).ThenBy(a => a.Id).Take(20).ToListAsync();
        }
        if (!string.IsNullOrWhiteSpace(model.ContributorSearch))
        {
            var term = model.ContributorSearch.ToLower();
            model.Contributors = await _db.Contributors.AsNoTracking()
                .Where(c => c.Name.ToLower().Contains(term))
                .OrderBy(c => c.Name)
                .ThenBy(c => c.Id)
                .Take(20)
                .ToListAsync();
        }

        if (!string.IsNullOrWhiteSpace(model.TagSearch) || !string.IsNullOrWhiteSpace(model.TagType))
        {
            var tags = _db.Tags.AsNoTracking()
                .Where(tag => !tag.TrackTags.Any(t => t.TrackId == id));

            if (!string.IsNullOrWhiteSpace(model.TagSearch))
            {
                var term = model.TagSearch.ToLower();
                tags = tags.Where(t => t.Name.ToLower().Contains(term) || t.Slug.ToLower().Contains(term));
            }

            if (!string.IsNullOrWhiteSpace(model.TagType))
            {
                tags = tags.Where(t => t.TagType == model.TagType);
            }

            model.Tags = await tags.OrderBy(t => t.TagType)
                .ThenBy(t => t.Name)
                .ThenBy(t => t.Id)
                .Take(20)
                .ToListAsync();
        }

        return View(model);
    }

    [HttpGet]
    public async Task<IActionResult> Audio(Guid id)
    {
        var track = await ManagedTracks().AsNoTracking().FirstOrDefaultAsync(t => t.Id == id);
        if (track == null)
        {
            return NotFound();
        }
        var webRoot = _env.WebRootPath ?? Path.Combine(_env.ContentRootPath, "wwwroot");
        var root = Path.GetFullPath(Path.Combine(webRoot, "uploads", "tracks")) + Path.DirectorySeparatorChar;
        string path;
        if (track.AudioPath.StartsWith("/uploads/tracks/", StringComparison.Ordinal))
        {
            path = Path.GetFullPath(Path.Combine(webRoot, track.AudioPath.TrimStart('/')));
        }
        else if (track.AudioPath.StartsWith("App_Data/tracks/", StringComparison.Ordinal))
        {
            // Read older uploads without changing existing database records.
            // New uploads are always written to wwwroot/uploads.
            root = Path.GetFullPath(Path.Combine(_env.ContentRootPath, "App_Data", "tracks")) + Path.DirectorySeparatorChar;
            path = Path.GetFullPath(Path.Combine(_env.ContentRootPath, track.AudioPath));
        }
        else
        {
            return NotFound();
        }
        var ext = Path.GetExtension(path).ToLowerInvariant();
        if (!path.StartsWith(root, StringComparison.Ordinal) || ext is not (".mp3" or ".flac") || !System.IO.File.Exists(path))
        {
            return NotFound();
        }
        return PhysicalFile(path, ext == ".mp3" ? "audio/mpeg" : "audio/flac", enableRangeProcessing: true);
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> AddArtist(Guid id, Guid selectedArtistId, string artistRole, int position)
    {
        if (!await ManagedTracks().AnyAsync(t => t.Id == id))
        {
            return NotFound();
        }
        if (!ModelState.IsValid || position < 1 || artistRole is not ("primary" or "featured" or "producer"))
        {
            return Error(id, "Choose a valid artist role and a positive position.");
        }
        if (!await _db.Artists.AnyAsync(a => a.Id == selectedArtistId))
        {
            return Error(id, "Artist not found.");
        }
        if (await _db.TrackArtists.AnyAsync(a => a.TrackId == id && a.ArtistId == selectedArtistId && a.ArtistRole == artistRole))
        {
            return Error(id, "This artist already has that role on the track.");
        }
        _db.TrackArtists.Add(new TrackArtist
        {
            TrackId = id,
            ArtistId = selectedArtistId,
            ArtistRole = artistRole,
            Position = position
        });
        return await SaveRelationship(id, "Artist added.");
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> AddContributor(Guid id, Guid contributorId, string contributionRole, int position)
    {
        if (!await ManagedTracks().AnyAsync(t => t.Id == id))
        {
            return NotFound();
        }
        contributionRole = contributionRole?.Trim() ?? string.Empty;
        if (!ModelState.IsValid || position < 1 || contributionRole.Length is < 1 or > 50)
        {
            return Error(id, "Enter a contribution role (up to 50 characters) and a positive position.");
        }
        if (!await _db.Contributors.AnyAsync(c => c.Id == contributorId))
        {
            return Error(id, "Contributor not found.");
        }
        if (await _db.TrackContributors.AnyAsync(c => c.TrackId == id && c.ContributorId == contributorId && c.ContributionRole == contributionRole))
        {
            return Error(id, "This contributor already has that role on the track.");
        }
        _db.TrackContributors.Add(new TrackContributor
        {
            TrackId = id,
            ContributorId = contributorId,
            ContributionRole = contributionRole,
            Position = position
        });
        return await SaveRelationship(id, "Contributor added.");
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> AddTag(Guid id, Guid tagId)
    {
        if (!await ManagedTracks().AnyAsync(t => t.Id == id))
        {
            return NotFound();
        }
        if (!ModelState.IsValid || !await _db.Tags.AnyAsync(t => t.Id == tagId))
        {
            return Error(id, "Select a valid tag.");
        }
        if (await _db.TrackTags.AnyAsync(t => t.TrackId == id && t.TagId == tagId))
        {
            return Error(id, "This tag is already assigned.");
        }
        _db.TrackTags.Add(new TrackTag
        {
            TrackId = id,
            TagId = tagId,
            AddedByUserId = _currentUser.Id,
            CreatedAt = DateTime.UtcNow
        });
        return await SaveRelationship(id, "Tag added.");
    }

    private async Task<IActionResult> SaveRelationship(Guid id, string message)
    {
        try
        {
            var track = await ManagedTracks().FirstAsync(t => t.Id == id);
            track.UpdatedAt = DateTime.UtcNow;
            await _db.SaveChangesAsync();
            TempData["TrackSuccess"] = message;
        }
        catch (DbUpdateException ex)
        {
            _logger.LogWarning(ex, "Could not update track {TrackId}", id);
            TempData["TrackError"] = ex.InnerException is PostgresException { SqlState: PostgresErrorCodes.UniqueViolation }
                ? "This entry has already been added." : "The change could not be saved. Please retry.";
        }
        return ManageRedirect(id);
    }

    private IActionResult Error(Guid id, string message)
    {
        TempData["TrackError"] = message;
        return ManageRedirect(id);
    }

    private RedirectToActionResult ManageRedirect(Guid id) => RedirectToAction(nameof(Edit), new
    {
        area = "For_artists",
        id,
        artistId = _currentArtist.Id
    });
}
