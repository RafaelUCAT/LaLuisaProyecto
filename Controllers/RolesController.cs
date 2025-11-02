using Microsoft.AspNetCore.Mvc;
using ProyectoLuisa.Data;
using ProyectoLuisa.Models;
using Microsoft.EntityFrameworkCore;

namespace ProyectoLuisa.Controllers
{
    public class RolesController : Controller
    {
        private readonly ApplicationDbContext _context;
        public RolesController(ApplicationDbContext context) => _context = context;

        // ========= Constantes & helpers =========
        private const string AdminRole = "ADMIN";
        private static string Up(string? s) => (s ?? "").Trim().ToUpperInvariant();
        private static string Normalize(string? s)
        {
            var n = (s ?? "").Trim();
            while (n.Contains("  ")) n = n.Replace("  ", " ");
            return n;
        }

        private bool IsAdminSignedIn() => Up(HttpContext.Session.GetString("Rol")) == AdminRole;
        private static bool IsProtectedRole(string? r) => Up(r) == AdminRole;
        private IActionResult Denied() => View("~/Views/Shared/AccesoDenegado.cshtml");

        private bool RoleExists(string rolUp) =>
            _context.Usuarios.Any(u => u.Rol != null && u.Rol.Trim().ToUpper() == rolUp);

        // ========= Acciones =========

        // 📋 Lista
        public IActionResult Index()
        {
            if (!IsAdminSignedIn()) return Denied();

            var roles = _context.Usuarios
                .Where(u => !string.IsNullOrEmpty(u.Rol))
                .GroupBy(u => u.Rol!.Trim().ToUpper())
                .Select(g => new
                {
                    Nombre = g.Key,              // e.g. ADMIN, DOCENTE, COORDINADOR
                    Activo = g.Any(u => u.Activo),
                    Total = g.Count(),
                    Activos = g.Count(u => u.Activo),
                    Protegido = g.Key == AdminRole
                })
                .OrderBy(r => r.Nombre)
                .ToList();

            ViewBag.Roles = roles;
            return View();
        }

        // 🟢 Crear (permite cualquier rol salvo ADMIN)
        [HttpPost]
        [ValidateAntiForgeryToken]
        public IActionResult Crear(string nombreRol)
        {
            if (!IsAdminSignedIn()) return Denied();

            var display = Normalize(nombreRol);
            var rolUp = Up(display);

            if (string.IsNullOrWhiteSpace(rolUp))
            {
                TempData["Error"] = "El nombre del rol no puede estar vacío.";
                return RedirectToAction(nameof(Index));
            }

            if (rolUp == AdminRole)
            {
                TempData["Error"] = "El rol ADMIN está protegido y no puede crearse.";
                return RedirectToAction(nameof(Index));
            }

            if (RoleExists(rolUp))
            {
                TempData["Error"] = $"El rol '{display}' ya existe.";
                return RedirectToAction(nameof(Index));
            }

            var placeholder = new Usuario
            {
                Nombre = $"Rol-{display}",
                Correo = $"{rolUp.ToLower().Replace(" ", "")}@placeholder.local",
                Rol = rolUp,   // guardamos el nombre del rol en mayúsculas
                Activo = false
            };

            _context.Usuarios.Add(placeholder);
            _context.SaveChanges();

            TempData["Mensaje"] = $"Rol '{display}' creado correctamente.";
            return RedirectToAction(nameof(Index));
        }

        // 🟡 Editar (GET) – no aplica a ADMIN
        public IActionResult Editar(string nombreRol)
        {
            if (!IsAdminSignedIn()) return Denied();

            var rolUp = Up(Normalize(nombreRol));
            if (IsProtectedRole(rolUp))
            {
                TempData["Error"] = "El rol ADMIN está protegido y no puede editarse.";
                return RedirectToAction(nameof(Index));
            }

            ViewBag.RolActual = rolUp;
            return View();
        }

        // 🟢 Editar (POST) – renombra el rol a todos los usuarios con ese rol
        [HttpPost]
        [ValidateAntiForgeryToken]
        public IActionResult Editar(string rolActual, string nuevoRol)
        {
            if (!IsAdminSignedIn()) return Denied();

            var actualUp = Up(Normalize(rolActual));
            var nuevoUp  = Up(Normalize(nuevoRol));

            if (string.IsNullOrEmpty(nuevoUp))
            {
                TempData["Error"] = "El nombre del nuevo rol no puede estar vacío.";
                return RedirectToAction(nameof(Index));
            }

            if (IsProtectedRole(actualUp) || IsProtectedRole(nuevoUp))
            {
                TempData["Error"] = "El rol ADMIN está protegido y no puede cambiarse.";
                return RedirectToAction(nameof(Index));
            }

            if (actualUp == nuevoUp)
            {
                TempData["Mensaje"] = "No hay cambios que aplicar.";
                return RedirectToAction(nameof(Index));
            }

            if (RoleExists(nuevoUp))
            {
                TempData["Error"] = $"Ya existe un rol con el nombre '{nuevoUp}'.";
                return RedirectToAction(nameof(Index));
            }

            var usuarios = _context.Usuarios
                .Where(u => u.Rol != null && u.Rol.Trim().ToUpper() == actualUp)
                .ToList();

            if (!usuarios.Any())
            {
                TempData["Error"] = $"No se encontraron usuarios con el rol '{actualUp}'.";
                return RedirectToAction(nameof(Index));
            }

            foreach (var u in usuarios)
                u.Rol = nuevoUp;

            _context.SaveChanges();

            TempData["Mensaje"] = $"Rol '{actualUp}' actualizado a '{nuevoUp}' correctamente.";
            return RedirectToAction(nameof(Index));
        }

        // 🔻 Desactivar – todos salvo ADMIN
        [HttpPost]
        [ValidateAntiForgeryToken]
        public IActionResult Desactivar(string nombreRol)
        {
            if (!IsAdminSignedIn()) return Denied();

            var rolUp = Up(Normalize(nombreRol));
            if (IsProtectedRole(rolUp))
            {
                TempData["Error"] = "El rol ADMIN está protegido y no puede desactivarse.";
                return RedirectToAction(nameof(Index));
            }

            var usuarios = _context.Usuarios
                .Where(u => u.Rol != null && u.Rol.Trim().ToUpper() == rolUp && u.Activo)
                .ToList();

            foreach (var u in usuarios)
                u.Activo = false;

            _context.SaveChanges();
            TempData["Mensaje"] = $"Rol '{rolUp}' desactivado.";
            return RedirectToAction(nameof(Index));
        }

        // 🔁 Reactivar – todos salvo ADMIN
        [HttpPost]
        [ValidateAntiForgeryToken]
        public IActionResult Reactivar(string nombreRol)
        {
            if (!IsAdminSignedIn()) return Denied();

            var rolUp = Up(Normalize(nombreRol));
            if (IsProtectedRole(rolUp))
            {
                TempData["Error"] = "El rol ADMIN está protegido y no requiere reactivación.";
                return RedirectToAction(nameof(Index));
            }

            var usuarios = _context.Usuarios
                .Where(u => u.Rol != null && u.Rol.Trim().ToUpper() == rolUp && !u.Activo)
                .ToList();

            foreach (var u in usuarios)
                u.Activo = true;

            _context.SaveChanges();
            TempData["Mensaje"] = $"Rol '{rolUp}' reactivado.";
            return RedirectToAction(nameof(Index));
        }

        // 🗑️ Eliminar – todos salvo ADMIN (sin asignar null a Rol)
        [HttpPost]
        [ValidateAntiForgeryToken]
        public IActionResult Eliminar(string nombreRol)
        {
            if (!IsAdminSignedIn()) return Denied();

            var rolUp = Up(Normalize(nombreRol));
            if (IsProtectedRole(rolUp))
            {
                TempData["Error"] = "El rol ADMIN está protegido y no puede eliminarse.";
                return RedirectToAction(nameof(Index));
            }

            var usuarios = _context.Usuarios
                .Where(u => u.Rol != null && u.Rol.Trim().ToUpper() == rolUp)
                .ToList();

            foreach (var u in usuarios)
            {
                u.Activo = false;
                u.Rol = ""; // <- IMPORTANTE: no usar null (columna NOT NULL)
            }

            _context.SaveChanges();
            TempData["Mensaje"] = $"Rol '{rolUp}' eliminado.";
            return RedirectToAction(nameof(Index));
        }
    }
}

