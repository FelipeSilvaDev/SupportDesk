using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace PimIVSupportDesk.Controllers
{
    [Authorize] // só usuários logados veem o FAQ
    public class FaqController : Controller
    {
        public IActionResult Index()
        {
            return View();
        }
    }
}
