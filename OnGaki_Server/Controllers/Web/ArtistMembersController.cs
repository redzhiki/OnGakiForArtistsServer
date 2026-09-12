using Microsoft.AspNetCore.Mvc;

namespace OnGaki_Server.Controllers.Web
{
    public class ArtistMembersController : Controller
    {
        public IActionResult Index()
        {
            return View();
        }
    }
}
