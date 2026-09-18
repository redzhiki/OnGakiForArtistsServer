using System.Security.Claims;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using OnGaki_Server.Infrastructure.Persistence;

namespace OnGaki_Server.Areas.For_artists.Controllers
{
    [Area("For_artists")]
    [Authorize]
    public class ArtistMembersController : Controller
    {
        private readonly OnGakiDbContext _db;

        public ArtistMembersController(OnGakiDbContext db)
        {
            _db = db;
        }

        [HttpGet]
        public async Task<IActionResult> Index()
        {
            if (!Guid.TryParse(
                User.FindFirstValue(ClaimTypes.NameIdentifier),
                out var userId
            ))
                return Challenge();

            var memberships = await _db.ArtistMembers
                .AsNoTracking()
                .Where(m => m.UserId == userId)
                .Include(m => m.Artist)
                .OrderBy(m => m.Artist.Name)
                .ToListAsync();

            return View(memberships);
        }
    }
}
