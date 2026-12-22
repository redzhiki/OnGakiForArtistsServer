using Microsoft.AspNetCore.Mvc;

using Microsoft.AspNetCore.Authorization;
using OnGaki_Server.Infrastructure.Security.ArtistAccess;
using OnGaki_Server.Infrastructure.Persistence;
using Microsoft.EntityFrameworkCore;
using OnGaki_Server.Areas.For_artists.ViewModel;
using OnGaki_Server.Context;
using OnGaki_Server.Helper;
using SixLabors.ImageSharp;
using Npgsql;
using OnGaki_Server.Services;

namespace OnGaki_Server.Areas.For_artists.Controllers
{
    [Area("For_artists")]
    [Authorize(Policy = ArtistPolicies.EditReleases)]
    public class AlbumsController : Controller
    {
        private readonly OnGakiDbContext _db;
        private readonly ICurrentUser _currentUser;
        private readonly ICurrentArtist _currentArtist;
        private readonly ILogger<AlbumsController> _logger;
        private readonly UploadService _uploadService;

        public AlbumsController(OnGakiDbContext db, 
            ICurrentUser currentUser,
            ICurrentArtist currentArtist,
            ILogger<AlbumsController> logger,
            UploadService uploadService)
        {
            _db = db;
            _currentUser = currentUser;
            _currentArtist = currentArtist;
            _logger = logger;
            _uploadService = uploadService;
        }

        private IQueryable<Album> ManagedAlbums() => _db.Albums.Where(a =>
            a.AlbumArtists.Any(link => link.ArtistId == _currentArtist.Id));

        private RedirectToActionResult ReleasePage(string action, Guid id) =>
            RedirectToAction(action, new { area = "For_artists", id, artistId = _currentArtist.Id });

        private static bool IsDuplicate(DbUpdateException ex, string constraint) =>
            ex.InnerException is PostgresException pg &&
            pg.SqlState == PostgresErrorCodes.UniqueViolation && pg.ConstraintName == constraint;

        [HttpGet]
        public async Task<IActionResult> Index(string? search)
        {
            search = search?.Trim();
            ViewData["Search"] = search;
            var query = ManagedAlbums().AsNoTracking();
            if (!string.IsNullOrWhiteSpace(search))
            {
                var term = search.ToLower();
                query = query.Where(a => a.Title.ToLower().Contains(term) || a.Slug.ToLower().Contains(term));
            }
            return View(await query.OrderByDescending(a => a.UpdatedAt).ThenBy(a => a.Id).ToListAsync());
        }

        [HttpGet]
        public IActionResult Create() => View(new ReleaseViewModel());

        private async Task ValidateRelease(ReleaseViewModel model, Guid? id = null)
        {
            if (!ModelState.IsValid)
                return;
            if (!model.AlbumType.HasValue || !Enum.IsDefined(model.AlbumType.Value))
                ModelState.AddModelError(nameof(model.AlbumType), "Select a valid release type.");
            var excludedId = id ?? Guid.Empty;
            if (await _db.Albums.AnyAsync(a => a.Slug == model.Slug && a.Id != excludedId))
                ModelState.AddModelError(nameof(model.Slug), "This slug is already in use.");
            if (model.Cover != null)
            {
                var result = await Imagehelper.CheckImage(model.Cover);
                if (!result.IsSuccess)
                    ModelState.AddModelError(nameof(model.Cover), result.Message ?? "Invalid cover image.");
            }
        }

        private static void ApplyRelease(Album album, ReleaseViewModel model)
        {
            album.Title = model.Title.Trim();
            album.Slug = model.Slug;
            album.AlbumType = model.AlbumType!.Value.ToString();
            album.Decription = model.Description;
            // datetime-local has no offset. Keep the existing server-local time convention.
            album.RealeseAt = model.ReleaseAt?.ToUniversalTime();
            album.PublishedAt = model.PublishedAt?.ToUniversalTime();
            album.VisibleFrom = model.VisibleFrom?.ToUniversalTime();
            album.UpdatedAt = DateTime.UtcNow;
        }

        private string CoverFilePath(Guid id, string fileName) => Path.Combine(
            _uploadService.MediaRoot,
            "uploads", "albums", id.ToString(), fileName);

        private void DeleteNewCover(string? path)
        {
            if (path == null) return;
            try { System.IO.File.Delete(path); }
            catch (Exception ex) when (ex is IOException or UnauthorizedAccessException)
            { _logger.LogWarning(ex, "Could not remove unused cover file {Path}", path); }
        }

        private async Task<bool> SaveRelease(Album album, ReleaseViewModel model)
        {
            string? newFile = null;
            try
            {
                if (model.Cover != null)
                {
                    var fileName = $"{Guid.NewGuid():N}.png";
                    newFile = CoverFilePath(album.Id, fileName);
                    Directory.CreateDirectory(Path.GetDirectoryName(newFile)!);
                    await using var input = model.Cover.OpenReadStream();
                    using var image = await Image.LoadAsync(input);
                    await image.SaveAsPngAsync(newFile);
                    album.CoverPath = $"/uploads/albums/{album.Id}/{fileName}";
                }
                await _db.SaveChangesAsync();
                return true;
            }
            catch (DbUpdateException ex)
            {
                DeleteNewCover(newFile);
                _logger.LogError(ex, "Could not save release {AlbumId}", album.Id);
                if (IsDuplicate(ex, "albums_slug_key"))
                    ModelState.AddModelError(nameof(model.Slug), "This slug is already in use.");
                else
                    ModelState.AddModelError(string.Empty, "The release could not be saved. Please try again.");
            }
            catch (Exception ex) when (ex is IOException or UnauthorizedAccessException or UnknownImageFormatException or InvalidImageContentException)
            {
                DeleteNewCover(newFile);
                _logger.LogWarning(ex, "Could not save cover for release {AlbumId}", album.Id);
                ModelState.AddModelError(nameof(model.Cover), "The cover could not be saved. Please select a valid image and try again.");
            }
            return false;
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> Create(ReleaseViewModel model)
        {
            await ValidateRelease(model);
            if (!ModelState.IsValid) return View(model);
            var album = new Album
            {
                Id = Guid.NewGuid(), Status = "draft",
                CreatedByUserId = _currentUser.Id, CreatedAt = DateTime.UtcNow
            };
            ApplyRelease(album, model);
            album.AlbumArtists.Add(new AlbumArtist
            {
                ArtistId = _currentArtist.Id, ArtistRole = "primary", Position = 1
            });
            _db.Albums.Add(album);
            // Album and its artist link are committed in a single SaveChanges transaction.
            if (!await SaveRelease(album, model)) return View(model);
            TempData["ReleaseSuccess"] = "Release created.";
            return ReleasePage(nameof(Edit), album.Id);
        }

        [HttpGet]
        public async Task<IActionResult> Edit(Guid id)
        {
            var album = await ManagedAlbums().AsNoTracking().FirstOrDefaultAsync(a => a.Id == id);
            if (album == null) return NotFound();
            return View(new ReleaseViewModel
            {
                Id = album.Id, Title = album.Title, Slug = album.Slug,
                AlbumType = Enum.TryParse<AlbumType>(album.AlbumType, out var type) ? type : null,
                Description = album.Decription, ExistingCoverPath = album.CoverPath,
                ReleaseAt = album.RealeseAt?.ToLocalTime(),
                PublishedAt = album.PublishedAt?.ToLocalTime(),
                VisibleFrom = album.VisibleFrom?.ToLocalTime()
            });
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> Edit(ReleaseViewModel model, Guid id)
        {
            var album = await ManagedAlbums().FirstOrDefaultAsync(a => a.Id == id);
            if (album == null) return NotFound();
            model.Id = album.Id;
            model.ExistingCoverPath = album.CoverPath;
            await ValidateRelease(model, id);
            if (!ModelState.IsValid) return View(model);
            ApplyRelease(album, model);
            if (!await SaveRelease(album, model)) return View(model);
            TempData["ReleaseSuccess"] = "Release saved.";
            return ReleasePage(nameof(Edit), id);
        }

        [HttpGet]
        public async Task<IActionResult> Artists(Guid id, string? search)
        {
            var artistId = _currentArtist.Id;
            var album = await _db.Albums.AsNoTracking()
                .Where(a => a.Id == id && a.AlbumArtists.Any(link => link.ArtistId == artistId))
                .Select(a => new { a.Id, a.Title })
                .FirstOrDefaultAsync();

            if (album == null)
                return NotFound();

            var model = new ReleaseArtistsViewModel
            {
                AlbumId = album.Id,
                AlbumTitle = album.Title,
                CurrentArtistId = artistId,
                Search = search?.Trim(),
                Members = await _db.AlbumArtists.AsNoTracking()
                    .Where(a => a.AlbumId == id)
                    .Include(a => a.Artist)
                    .OrderBy(a => a.Position).ThenBy(a => a.Artist.Name)
                    .ToListAsync()
            };

            if (!string.IsNullOrWhiteSpace(model.Search))
            {
                var term = model.Search.ToLower();
                model.SearchResults = await _db.Artists.AsNoTracking()
                    .Where(a => a.Name.ToLower().Contains(term) || a.Slug.ToLower().Contains(term))
                    .OrderBy(a => a.Name).ThenBy(a => a.Id)
                    .Take(10).ToListAsync();
            }

            return View(model);
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> AddArtist(
            Guid id,
            Guid selectedArtistId,
            string artistRole,
            int position,
            string? search)
        {
            if (!await ManagedAlbums().AnyAsync(a => a.Id == id)) return NotFound();
            string? error = null;
            if (!ModelState.IsValid || position < 1 || artistRole is not ("primary" or "featured" or "producer"))
                error = "Choose a valid role and a position greater than zero.";
            else if (!await _db.Artists.AnyAsync(a => a.Id == selectedArtistId))
                error = "The selected artist no longer exists.";
            else if (await _db.AlbumArtists.AnyAsync(a => a.AlbumId == id && a.ArtistId == selectedArtistId && a.ArtistRole == artistRole))
                error = "This artist already has that role in the release.";

            if (error == null)
            {
                _db.AlbumArtists.Add(new AlbumArtist
                {
                    AlbumId = id, ArtistId = selectedArtistId, ArtistRole = artistRole, Position = position
                });
                try { await _db.SaveChangesAsync(); TempData["ReleaseSuccess"] = "Artist added."; }
                catch (DbUpdateException ex)
                {
                    _logger.LogWarning(ex, "Could not add artist to release {AlbumId}", id);
                    error = IsDuplicate(ex, "album_artists_pkey")
                        ? "This artist already has that role in the release."
                        : "The artist could not be added. Please try again.";
                }
            }
            if (error != null) TempData["ReleaseError"] = error;

            return RedirectToAction("Artists", new
            {
                area = "For_artists",
                id,
                artistId = _currentArtist.Id,
                search
            });
        }

        private async Task PopulateCountryExclusions(
            CountryExlusionsViewModel model, Guid id, string title)
        {
            model.AlbumId = id;
            model.ArtistId = _currentArtist.Id;
            model.AlbumTitle = title;
            model.Exclusions = await _db.AlbumCountryExclusions.AsNoTracking()
                .Where(e => e.AlbumId == id)
                .Include(e => e.CountryCodeNavigation)
                .OrderBy(e => e.CountryCodeNavigation.Name)
                .ToListAsync();
            model.Countries = await _db.Countries.AsNoTracking()
                .Where(c => !c.AlbumCountryExclusions.Any(e => e.AlbumId == id))
                .OrderBy(c => c.Name)
                .ToListAsync();
        }

        [HttpGet]
        public async Task<IActionResult> CountryExclusions(Guid id)
        {
            var artistId = _currentArtist.Id;
            var album = await _db.Albums.AsNoTracking()
                .Where(a => a.Id == id && a.AlbumArtists.Any(link => link.ArtistId == artistId))
                .Select(a => new { a.Title })
                .FirstOrDefaultAsync();
            if (album == null)
                return NotFound();

            var model = new CountryExlusionsViewModel();
            await PopulateCountryExclusions(model, id, album.Title);
            return View(model);
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> CountryExclusions(
            Guid id, [Bind("CountryCode,Reason")] CountryExlusionsViewModel model)
        {
            var artistId = _currentArtist.Id;
            var album = await _db.Albums.AsNoTracking()
                .Where(a => a.Id == id && a.AlbumArtists.Any(link => link.ArtistId == artistId))
                .Select(a => new { a.Title })
                .FirstOrDefaultAsync();
            if (album == null)
                return NotFound();

            if (ModelState.IsValid)
            {
                if (!await _db.Countries.AnyAsync(c => c.Code == model.CountryCode))
                    ModelState.AddModelError(nameof(model.CountryCode), "Select a valid country.");
                else if (await _db.AlbumCountryExclusions.AnyAsync(e => e.AlbumId == id && e.CountryCode == model.CountryCode))
                    ModelState.AddModelError(nameof(model.CountryCode), "This country is already excluded.");
            }

            if (ModelState.IsValid)
            {
                var exclusion = new AlbumCountryExclusion
                {
                    AlbumId = id,
                    CountryCode = model.CountryCode,
                    Reason = model.Reason.Trim(),
                    AddedByUserId = _currentUser.Id,
                    CreatedAt = DateTime.UtcNow
                };
                _db.AlbumCountryExclusions.Add(exclusion);
                try
                {
                    await _db.SaveChangesAsync();
                    TempData["CountryExclusionSuccess"] = "Country exclusion added.";
                    return RedirectToAction(nameof(CountryExclusions), new { area = "For_artists", id, artistId });
                }
                catch (DbUpdateException ex) when (ex.InnerException is Npgsql.PostgresException
                    { SqlState: Npgsql.PostgresErrorCodes.UniqueViolation, ConstraintName: "album_country_exclusions_pkey" })
                {
                    _db.Entry(exclusion).State = EntityState.Detached;
                    ModelState.AddModelError(nameof(model.CountryCode), "This country is already excluded.");
                }
                catch (DbUpdateException ex)
                {
                    _logger.LogError(ex, "Could not save country exclusion for {AlbumId}", id);
                    _db.Entry(exclusion).State = EntityState.Detached;
                    ModelState.AddModelError(string.Empty, "The exclusion could not be saved. Please try again.");
                }
            }

            await PopulateCountryExclusions(model, id, album.Title);
            return View(model);
        }

        private IQueryable<Track> AvailableTracks() => _db.Tracks.Where(t =>
            t.Status == "published" || t.TrackArtists.Any(a => a.ArtistId == _currentArtist.Id));

        private async Task<ReleaseTrackSlotsViewModel> LoadSlots(Guid id, Guid? slotId = null,
            string? search = null, AlbumTrackSlotViewModel? input = null)
        {
            var model = new ReleaseTrackSlotsViewModel
            {
                AlbumId = id, ArtistId = _currentArtist.Id, SelectedSlotId = slotId,
                Search = search?.Trim(),
                Input = input ?? new AlbumTrackSlotViewModel { DiskNumber = 1, TrackNumber = 1 },
                Slots = await _db.AlbumTrackSlots.AsNoTracking().Where(s => s.AlbumId == id)
                    .Include(s => s.Track).OrderBy(s => s.DiscNumber).ThenBy(s => s.TrackNumber).ToListAsync()
            };
            if (slotId.HasValue && !string.IsNullOrWhiteSpace(model.Search))
            {
                var term = model.Search.ToLower();
                model.SearchResults = await AvailableTracks().AsNoTracking()
                    .Where(t => t.Title.ToLower().Contains(term) || t.Slug.ToLower().Contains(term))
                    .OrderBy(t => t.Title).ThenBy(t => t.Id).Take(20).ToListAsync();
            }
            return model;
        }

        [HttpGet]
        public async Task<IActionResult> TrackSlots(Guid id, Guid? slotId, string? search)
        {
            if (!await ManagedAlbums().AnyAsync(a => a.Id == id)) return NotFound();
            if (slotId.HasValue && !await _db.AlbumTrackSlots.AnyAsync(s => s.AlbumId == id && s.Id == slotId))
                return NotFound();
            return View(await LoadSlots(id, slotId, search));
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> SetSlotTrack(Guid id, Guid slotId, Guid? trackId)
        {
            if (!ModelState.IsValid) return BadRequest();
            if (!await ManagedAlbums().AnyAsync(a => a.Id == id)) return NotFound();
            var slot = await _db.AlbumTrackSlots.FirstOrDefaultAsync(s => s.Id == slotId && s.AlbumId == id);
            if (slot == null) return NotFound();
            if (trackId.HasValue && !await AvailableTracks().AnyAsync(t => t.Id == trackId.Value))
                TempData["ReleaseError"] = "The selected track is not available.";
            else
            {
                slot.TrackId = trackId;
                try { await _db.SaveChangesAsync(); TempData["ReleaseSuccess"] = "Track slot updated."; }
                catch (DbUpdateException ex)
                {
                    _logger.LogWarning(ex, "Could not update slot {SlotId}", slotId);
                    TempData["ReleaseError"] = "The track slot could not be updated. Please try again.";
                }
            }
            return ReleasePage(nameof(TrackSlots), id);
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> TrackSlot(Guid id, [Bind(Prefix = "Input")] AlbumTrackSlotViewModel model)
        {
            if (!await ManagedAlbums().AnyAsync(a => a.Id == id)) return NotFound();
            if (model.TrackId.HasValue && !await AvailableTracks().AnyAsync(t => t.Id == model.TrackId.Value))
                ModelState.AddModelError("Input.TrackId", "Select an available track or leave the slot empty.");
            if (await _db.AlbumTrackSlots.AnyAsync(s => s.AlbumId == id && s.DiscNumber == model.DiskNumber && s.TrackNumber == model.TrackNumber))
                ModelState.AddModelError("Input.TrackNumber", "This disc already has a slot at that position.");
            if (!ModelState.IsValid) return View("TrackSlots", await LoadSlots(id, input: model));
            var slot = new AlbumTrackSlot
            {
                AlbumId = id, TrackId = model.TrackId, DiscNumber = model.DiskNumber,
                TrackNumber = model.TrackNumber, PlaceholderTitle = model.PlaceholderTitle,
                IsVisibleBeforeRelease = model.IsVisibleBefore,
                ShowTitleBeforeRealese = model.ShowTitleBeforeRelease,
                VisibleFrom = model.VisibleFrom?.ToUniversalTime(), CreatedAt = DateTime.UtcNow
            };
            _db.AlbumTrackSlots.Add(slot);
            try { await _db.SaveChangesAsync(); }
            catch (DbUpdateException ex)
            {
                _logger.LogWarning(ex, "Could not create slot for release {AlbumId}", id);
                _db.Entry(slot).State = EntityState.Detached;
                ModelState.AddModelError(string.Empty, IsDuplicate(ex, "album_track_slots_album_id_disc_number_track_number_key")
                    ? "This disc already has a slot at that position."
                    : "The slot could not be saved. Please try again.");
                return View("TrackSlots", await LoadSlots(id, input: model));
            }
            TempData["ReleaseSuccess"] = "Track slot created.";
            return ReleasePage(nameof(TrackSlots), id);
        }
    }
}
