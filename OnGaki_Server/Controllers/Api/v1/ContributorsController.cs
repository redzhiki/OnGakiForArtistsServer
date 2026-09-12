using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Mvc;

namespace OnGaki_Server.Controllers.Api.v1
{
    public class ContributorsController : Controller
    {
        // GET: ContributorsController
        public ActionResult Index()
        {
            return View();
        }

        // GET: ContributorsController/Details/5
        public ActionResult Details(int id)
        {
            return View();
        }

        // GET: ContributorsController/Create
        public ActionResult Create()
        {
            return View();
        }

        // POST: ContributorsController/Create
        [HttpPost]
        [ValidateAntiForgeryToken]
        public ActionResult Create(IFormCollection collection)
        {
            try
            {
                return RedirectToAction(nameof(Index));
            }
            catch
            {
                return View();
            }
        }

        // GET: ContributorsController/Edit/5
        public ActionResult Edit(int id)
        {
            return View();
        }

        // POST: ContributorsController/Edit/5
        [HttpPost]
        [ValidateAntiForgeryToken]
        public ActionResult Edit(int id, IFormCollection collection)
        {
            try
            {
                return RedirectToAction(nameof(Index));
            }
            catch
            {
                return View();
            }
        }

        // GET: ContributorsController/Delete/5
        public ActionResult Delete(int id)
        {
            return View();
        }

        // POST: ContributorsController/Delete/5
        [HttpPost]
        [ValidateAntiForgeryToken]
        public ActionResult Delete(int id, IFormCollection collection)
        {
            try
            {
                return RedirectToAction(nameof(Index));
            }
            catch
            {
                return View();
            }
        }
    }
}
