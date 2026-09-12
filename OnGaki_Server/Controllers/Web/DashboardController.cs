using Microsoft.AspNetCore.Mvc;

namespace OnGaki_Server.Controllers.Web
{
    public class DashboardController : Controller
    {
        public IActionResult Index()
        {
            return View();
        }
    }
}
