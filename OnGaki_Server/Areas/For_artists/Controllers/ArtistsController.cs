using Microsoft.AspNetCore.Mvc;

using Microsoft.AspNetCore.Authorization;
using OnGaki_Server.Infrastructure.Security.ArtistAccess;
using OnGaki_Server.Areas.For_artists.ViewModel;
using OnGaki_Server.Checker;
using OnGaki_Server.Infrastructure.Persistence;
using OnGaki_Server.Context;
using Microsoft.EntityFrameworkCore;
using OnGaki_Server.Services;

namespace OnGaki_Server.Areas.For_artists.Controllers
{
    [Area("For_artists")]
    [Authorize(Policy = ArtistPolicies.Acces)]
    public partial class ArtistsController : Controller
    {
        private readonly OnGakiDbContext _db;
        private readonly ICurrentArtist _currentArtist;

        private readonly UploadService _uploadService;
        private readonly ILogger<ArtistsController> _logger;

        public ArtistsController(
            OnGakiDbContext db,
            ICurrentArtist currentArtist,
            UploadService uploadService,
            ILogger<ArtistsController> logger)
        {
            _db = db;
            _currentArtist = currentArtist;
            _uploadService = uploadService;
            _logger = logger;
        }

        public IActionResult Index()
        {
            return View();
        }

        [HttpGet]
        public IActionResult Unverified()
        {
            return View();
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> Unverified(ArtistViewModel model)
        {
            if (!ModelState.IsValid)
                return View(model);

            if (SlugHelper.CheckSug(model.Slug))
            {
                ModelState.AddModelError("Slug", "The slug can only contain: a-z, A-Z, 0-9, _, and -.");
                return View(model);
            }
            var unverifiedArtist = new Artist
            {
                Name = model.Name,
                Slug = model.Slug,
                Description = null,
                CountryCode = null,
                VerificationStatus = "unverified",
                AvatarPath = null,
                HeaderPath = null,
                CardTheme = "{}",
                CreatedAt = DateTime.UtcNow,
                UpdatedAt = DateTime.UtcNow
            };

            try
            {
                var artistEntity = await _db.Artists.AddAsync(unverifiedArtist);
                await _db.SaveChangesAsync();
                return RedirectToAction("Index", "Albums", new {area = "For_artists", artistId = _currentArtist.Id});
            }
            catch (Exception ex)
            {
                return BadRequest (ex.Message);
            }        
        }
    }
}
