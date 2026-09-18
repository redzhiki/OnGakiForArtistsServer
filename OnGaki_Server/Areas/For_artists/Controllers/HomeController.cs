using System.Security.Claims;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using OnGaki_Server.Infrastructure.Persistence;

namespace OnGaki_Server.Areas.For_artists.Controllers
{
    public class HomeController : Controller
    {
        [Area("For_artists")]
        public IActionResult Index()
        {
            return View();
        }
    }
}