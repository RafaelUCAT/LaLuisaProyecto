using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Http;
using ProyectoLuisa.Data;
using ProyectoLuisa.Models;
using System.Linq;

namespace ProyectoLuisa.Controllers
{
    public class HorariosController : Controller
    {
        private readonly ApplicationDbContext _context;

        public HorariosController(ApplicationDbContext context)
        {
            _context = context;
        }

        // ========= Helpers de sesión / permisos =========
        private string RolUp() => (HttpContext.Session.GetString("Rol") ?? string.Empty).ToUpperInvariant();
        private bool PuedeCRUD()
        {
            var r = RolUp();
            return r == "ADMIN" || r == "DOCENTE";
        }
        private IActionResult Denegado() => View("~/Views/Shared/AccesoDenegado.cshtml");

        // ========= Index (público con filtro por sección) =========
        public IActionResult Index(string? seccion)
        {
            var q = _context.Horarios.AsQueryable();

            if (!string.IsNullOrWhiteSpace(seccion))
            {
                var s = seccion.Trim().ToLower();
                q = q.Where(h => h.Seccion != null && h.Seccion.ToLower() == s);
            }

            // Combo de secciones
            ViewBag.Secciones = _context.Horarios
                .Where(h => !string.IsNullOrEmpty(h.Seccion))
                .Select(h => h.Seccion!)
                .Distinct()
                .OrderBy(s => s)
                .ToList();

            ViewBag.SeccionSeleccionada = seccion;

            var items = q
                .OrderBy(h => h.Seccion)
                .ThenBy(h => h.DiaSemana)
                .ThenBy(h => h.HoraInicio)
                .ToList();

            return View(items);
        }

        // ========= Crear =========
        [HttpGet]
        public IActionResult Crear()
        {
            if (!PuedeCRUD()) return Denegado();
            return View();
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        public IActionResult Crear(Horario model)
        {
            if (!PuedeCRUD()) return Denegado();
            if (!ModelState.IsValid) return View(model);

            // ✅ Asegurar FK válida (DocenteId) con el usuario en sesión
            var usuarioId = HttpContext.Session.GetInt32("UsuarioId");
            if (usuarioId == null || !_context.Usuarios.Any(u => u.Id == usuarioId.Value))
            {
                TempData["Error"] = "No se pudo determinar el usuario creador del horario.";
                return RedirectToAction(nameof(Index));
            }
            model.DocenteId = usuarioId.Value;

            // Limpieza ligera
            model.Seccion = (model.Seccion ?? string.Empty).Trim();
            model.Materia = (model.Materia ?? string.Empty).Trim();
            model.DiaSemana = (model.DiaSemana ?? string.Empty).Trim();

            _context.Horarios.Add(model);
            _context.SaveChanges();
            return RedirectToAction(nameof(Index));
        }

        // ========= Editar =========
        [HttpGet]
        public IActionResult Editar(int id)
        {
            if (!PuedeCRUD()) return Denegado();

            var h = _context.Horarios.Find(id);
            if (h == null) return NotFound();
            return View(h);
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        public IActionResult Editar(Horario model)
        {
            if (!PuedeCRUD()) return Denegado();
            if (!ModelState.IsValid) return View(model);

            var h = _context.Horarios.Find(model.Id);
            if (h == null) return NotFound();

            h.Materia = (model.Materia ?? string.Empty).Trim();
            h.DiaSemana = (model.DiaSemana ?? string.Empty).Trim();
            h.HoraInicio = model.HoraInicio;
            h.HoraFin = model.HoraFin;
            h.Seccion = (model.Seccion ?? string.Empty).Trim();

            // ✅ Si por alguna razón DocenteId es 0/NULL, re-asignarlo desde la sesión para no romper FK
            if (h.DocenteId <= 0)
            {
                var usuarioId = HttpContext.Session.GetInt32("UsuarioId");
                if (usuarioId != null && _context.Usuarios.Any(u => u.Id == usuarioId.Value))
                    h.DocenteId = usuarioId.Value;
            }

            _context.SaveChanges();
            return RedirectToAction(nameof(Index));
        }

        // ========= Eliminar =========
        [HttpPost]
        [ValidateAntiForgeryToken]
        public IActionResult Eliminar(int id)
        {
            if (!PuedeCRUD()) return Denegado();

            var h = _context.Horarios.Find(id);
            if (h == null) return NotFound();

            _context.Horarios.Remove(h);
            _context.SaveChanges();
            return RedirectToAction(nameof(Index));
        }
    }
}
