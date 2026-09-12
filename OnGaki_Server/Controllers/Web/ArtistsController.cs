using Microsoft.AspNetCore.Mvc;

namespace OnGaki_Server.Controllers.Web
{
    public class ArtistsController : Controller
    {
        public IActionResult Index()
        {
            return View();
        }
    }
}
