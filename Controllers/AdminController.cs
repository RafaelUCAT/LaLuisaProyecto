using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using ProyectoLuisa.Data;
using ProyectoLuisa.Models;
using ProyectoLuisa.Services;
using System.Security.Cryptography;
using System.Text;

namespace ProyectoLuisa.Controllers
{
    public class AdminController : Controller
    {
        private readonly ApplicationDbContext _context;
        private readonly EmailService _emailService;

        public AdminController(ApplicationDbContext context, EmailService emailService)
        {
            _context = context;
            _emailService = emailService;
        }

        // ========== Helpers ==========
        private static string Up(string? s) => (s ?? "").Trim().ToUpperInvariant();
        private static string Norm(string? s)
        {
            var n = (s ?? "").Trim();
            while (n.Contains("  ")) n = n.Replace("  ", " ");
            return n;
        }
        private bool IsAdminSession() => Up(HttpContext.Session.GetString("Rol")) == "ADMIN";
        private IActionResult Denied() => View("~/Views/Shared/AccesoDenegado.cshtml");

        // ========== Panel ==========
        public IActionResult Index()
        {
            if (!IsAdminSession()) return Denied();

            var usuarios = _context.Usuarios
                .Where(u => !string.IsNullOrEmpty(u.Rol) && u.Rol!.Trim().ToLower() != "admin")
                .OrderByDescending(u => u.FechaCreacion)
                .ToList();

            return View(usuarios);
        }

        // ========== Editar (no cambia contraseña) ==========
        [HttpPost]
        [ValidateAntiForgeryToken]
        public IActionResult Editar(int id, string nombre, string correo)
        {
            if (!IsAdminSession()) return Unauthorized();

            var usuario = _context.Usuarios.Find(id);
            if (usuario == null) return NotFound();

            nombre = Norm(nombre);
            correo = Norm(correo);

            // EF-safe case-insensitive check
            var correoLower = correo.ToLower();
            bool correoDuplicado = _context.Usuarios
                .Any(u => u.Id != id && u.Correo != null && u.Correo.ToLower() == correoLower);
            if (correoDuplicado) return BadRequest("Ya existe otro usuario con ese correo.");

            usuario.Nombre = nombre;
            usuario.Correo = correo;

            _context.SaveChanges();
            return Ok();
        }

        // =========================================================
        // =============== INVITAR / CREAR USUARIO =================
        // =========================================================

        // GET: usa la vista existente "CrearDocente.cshtml" pero con roles dinámicos
        public IActionResult CrearDocente()
        {
            if (!IsAdminSession()) return Denied();

            ViewBag.Roles = _context.Usuarios
                .Where(u => !string.IsNullOrEmpty(u.Rol))
                .Select(u => u.Rol!.Trim().ToLower())
                .Distinct()
                .Where(r => r != "admin") // excluir ADMIN
                .OrderBy(r => r)
                .ToList();

            return View("CrearDocente"); // tu vista existente
        }

        // (Compatibilidad) Si en algún lugar llaman a /Admin/Invitar (GET)
        [HttpGet("/Admin/Invitar")]
        public IActionResult InvitarGet() => CrearDocente();

        // POST: crear usuario con el rol elegido (si no viene, usa DOCENTE)
        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> CrearDocente(string nombre, string correo, string? rol)
        {
            if (!IsAdminSession()) return Denied();

            nombre = Norm(nombre);
            correo = Norm(correo);
            var rolUp = string.IsNullOrWhiteSpace(rol) ? "DOCENTE" : Up(rol);

            if (string.IsNullOrWhiteSpace(nombre) ||
                string.IsNullOrWhiteSpace(correo) ||
                string.IsNullOrWhiteSpace(rolUp))
            {
                TempData["Error"] = "Completa todos los campos.";
                return RedirectToAction(nameof(CrearDocente));
            }

            if (rolUp == "ADMIN")
            {
                TempData["Error"] = "No puedes invitar usuarios con rol ADMIN.";
                return RedirectToAction(nameof(CrearDocente));
            }

            // Correo duplicado (case-insensitive, EF-safe)
            var correoLower = correo.ToLower();
            if (await _context.Usuarios.AnyAsync(u => u.Correo != null && u.Correo.ToLower() == correoLower))
            {
                TempData["Error"] = "Ya existe un usuario con este correo.";
                return RedirectToAction(nameof(CrearDocente));
            }

            // Verifica que el rol exista hoy en el sistema (se obtiene de Usuarios.Rol)
            var rolLower = rolUp.ToLower();
            bool rolExiste = await _context.Usuarios
                .AnyAsync(u => u.Rol != null && u.Rol.Trim().ToLower() == rolLower);
            if (!rolExiste)
            {
                TempData["Error"] = $"El rol '{rolUp}' no existe en el sistema.";
                return RedirectToAction(nameof(CrearDocente));
            }

            // Generar contraseña temporal
            string tempPass = Guid.NewGuid().ToString("N")[..8];
            string hash = Convert.ToBase64String(SHA256.HashData(Encoding.UTF8.GetBytes(tempPass)));

            var usuario = new Usuario
            {
                Nombre = nombre,
                Correo = correo,
                Rol = rolUp,   // guardamos en MAYÚSCULAS para consistencia
                ContrasenaHash = hash,
                Activo = false,
                FechaCreacion = DateTime.Now
            };

            _context.Usuarios.Add(usuario);
            await _context.SaveChangesAsync();

            // Enlace de activación
            var link = Url.Action("ActivarCuenta", "Account", new { email = correo }, Request.Scheme) ?? "#";
            string html = $@"
                <h2>Invitación a la Plataforma</h2>
                <p>Hola {nombre}, has sido invitado con el rol <b>{rolUp}</b>.</p>
                <p>Tu contraseña temporal es: <b>{tempPass}</b></p>
                <p>Activa tu cuenta aquí:</p>
                <a href=""{link}"">Activar mi cuenta</a>";

            await _emailService.EnviarCorreoAsync(correo, "Invitación a la plataforma", html);

            TempData["Mensaje"] = "Invitación enviada correctamente.";
            return RedirectToAction(nameof(Index));
        }

        // ===== Reenviar invitación (no cambia password) =====
        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> ReenviarInvitacion(int id)
        {
            if (!IsAdminSession()) return Denied();

            var usuario = await _context.Usuarios.FirstOrDefaultAsync(u => u.Id == id);
            if (usuario == null) return NotFound();
            if (Up(usuario.Rol) == "ADMIN")
            {
                TempData["Error"] = "No se puede reenviar invitación a ADMIN.";
                return RedirectToAction(nameof(Index));
            }

            var link = Url.Action("ActivarCuenta", "Account", new { email = usuario.Correo }, Request.Scheme) ?? "#";
            string html = $@"
                <h2>Reenvío de Invitación</h2>
                <p>Hola {usuario.Nombre}, te reenviamos el enlace para activar tu cuenta.</p>
                <p><strong>Tu contraseña NO ha sido cambiada.</strong></p>
                <p>Activa tu cuenta aquí:</p>
                <a href=""{link}"">Activar mi cuenta</a>";

            await _emailService.EnviarCorreoAsync(usuario.Correo, "Reenvío de invitación", html);

            TempData["Mensaje"] = "Invitación reenviada. La contraseña no fue cambiada.";
            return RedirectToAction(nameof(Index));
        }

        // ===== Eliminar usuario (general, excepto ADMIN) =====
        [HttpPost]
        [ValidateAntiForgeryToken]
        public IActionResult EliminarUsuario(int id)
        {
            if (!IsAdminSession()) return Denied();

            var usuario = _context.Usuarios.FirstOrDefault(u => u.Id == id);
            if (usuario == null)
            {
                TempData["Error"] = "Usuario no encontrado.";
                return RedirectToAction(nameof(Index));
            }
            if (Up(usuario.Rol) == "ADMIN")
            {
                TempData["Error"] = "No puedes eliminar el usuario ADMIN.";
                return RedirectToAction(nameof(Index));
            }

            _context.Usuarios.Remove(usuario);
            _context.SaveChanges();

            TempData["Mensaje"] = "Usuario eliminado correctamente.";
            return RedirectToAction(nameof(Index));
        }

        // ===== Compatibilidad de rutas antiguas =====
        [HttpPost("/Admin/Invitar")]
        [ValidateAntiForgeryToken]
        public Task<IActionResult> Invitar(string nombre, string correo, string rol)
            => CrearDocente(nombre, correo, rol);
    }
}
