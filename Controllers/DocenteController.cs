using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Http;

namespace ProyectoLuisa.Controllers
{
    public class DocenteController : Controller
    {
        // ===== Helpers de sesión/permisos =====
        private string RolUp() => (HttpContext.Session.GetString("Rol") ?? string.Empty).ToUpperInvariant();

        private bool SesionActiva() => HttpContext.Session.GetInt32("UsuarioId") != null;

        // Permitir ver el panel a DOCENTE y (opcional) ADMIN
        private bool PuedeVerPanelDocente()
        {
            var r = RolUp();
            return r == "DOCENTE";
        }

        private IActionResult Denegado() => View("~/Views/Shared/AccesoDenegado.cshtml");

        // ===== Panel principal del docente =====
        public IActionResult Inicio()
        {
            if (!SesionActiva() || !PuedeVerPanelDocente())
                return Denegado();

            ViewBag.Nombre = HttpContext.Session.GetString("Nombre");
            return View();
        }
    }
}

