using Microsoft.AspNetCore.Mvc;

namespace OnGaki_Server.Controllers.Web
{
    public class AlbumsController : Controller
    {
        public IActionResult Index()
        {
            return View();
        }
    }
}
