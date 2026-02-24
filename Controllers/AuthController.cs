using Microsoft.AspNetCore.Mvc;

namespace TicketSystem.Controllers
{
    public class AuthController : Controller
    {
        public IActionResult Index()
        {
            return View();
        }
    }
}
