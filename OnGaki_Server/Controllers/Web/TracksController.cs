using Microsoft.AspNetCore.Mvc;

namespace OnGaki_Server.Controllers.Web
{
    public class TracksController : Controller
    {
        public IActionResult Index()
        {
            return View();
        }
    }
}
