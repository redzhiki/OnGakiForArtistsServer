using System.Security.Claims;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using OnGaki_Server.Context;
using OnGaki_Server.Infrastructure.Persistence;
using OnGaki_Server.Infrastructure.Security.ArtistAccess;

namespace OnGaki_Server.Areas.For_artists.Controllers
{
    [Area("For_artists")]
    [Authorize]
    public class DashboardController : Controller
    {
        private readonly OnGakiDbContext _db;
        private readonly ICurrentArtist _currentArtist;
        private readonly IAuthorizationService _authorization;

        public DashboardController(
            OnGakiDbContext db,
            ICurrentArtist currentArtist,
            IAuthorizationService authorization)
        {
            _db = db;
            _currentArtist = currentArtist;
            _authorization = authorization;
        }

        [HttpGet]
        public async Task<IActionResult> Index()
        {
            if (!Guid.TryParse(
                User.FindFirstValue(ClaimTypes.NameIdentifier),
                out var userId
            ))
            {
                return Challenge();
            }

            var artistId = _currentArtist.Id;
            if (artistId == Guid.Empty)
                return RedirectToAction("Index", "ArtistMembers", new { area = "For_artists" });

            var access = await _authorization.AuthorizeAsync(
                User, resource: null, policyName: ArtistPolicies.Acces);

            if (!access.Succeeded)
                return Forbid();
            
            var membership = await _db.ArtistMembers
                .AsNoTracking()
                .Include(m => m.Artist)
                .FirstOrDefaultAsync(
                    m => m.UserId == userId &&
                    m.ArtistId == artistId
                );

            if (membership == null)
                return NotFound();

            return View(membership);
        }

        
    }
}
