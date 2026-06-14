using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace Parqueadero.Controllers
{
    [Authorize(Roles = "SuperUsuario")]
    public class SuperAdminApiDocsController : Controller
    {
        public IActionResult Index()
        {
            return View();
        }
    }
}
