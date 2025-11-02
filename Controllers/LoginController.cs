using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Http;
using Microsoft.EntityFrameworkCore;
using ProyectoLuisa.Data;
using ProyectoLuisa.Models;
using System.Security.Cryptography;
using System.Text;

namespace ProyectoLuisa.Controllers
{
    public class LoginController : Controller
    {
        private readonly ApplicationDbContext _context;

        public LoginController(ApplicationDbContext context)
        {
            _context = context;
        }

        // Helpers
        private static string Norm(string? s)
        {
            var n = (s ?? string.Empty).Trim();
            while (n.Contains("  ")) n = n.Replace("  ", " ");
            return n;
        }
        private static string Up(string? s) => (s ?? string.Empty).Trim().ToUpperInvariant();

        // GET: /Login
        [HttpGet]
        public IActionResult Index() => View();

        // POST: /Login
        [HttpPost]
        [ValidateAntiForgeryToken]
        public IActionResult Index(string correo, string contrasena)
        {
            correo = Norm(correo);
            contrasena = contrasena ?? string.Empty;

            if (string.IsNullOrWhiteSpace(correo) || string.IsNullOrWhiteSpace(contrasena))
            {
                ViewBag.Error = "Debes ingresar correo y contraseña.";
                return View();
            }

            // Hash de la contraseña ingresada
            string hash = Convert.ToBase64String(SHA256.HashData(Encoding.UTF8.GetBytes(contrasena)));

            // Buscar usuario por correo (case-insensitive) + hash
            var correoLower = correo.ToLower();
            var usuario = _context.Usuarios
                .FirstOrDefault(u =>
                    u.Correo != null && u.Correo.ToLower() == correoLower &&
                    u.ContrasenaHash == hash);

            if (usuario == null)
            {
                ViewBag.Error = "Correo o contraseña incorrectos.";
                return View();
            }

            // Cuenta desactivada
            if (!usuario.Activo)
            {
                ViewBag.Error = "Tu cuenta está desactivada. Contacta al administrador.";
                return View();
            }

            // Rol normalizado
            var rolUp = Up(usuario.Rol);

            // (Opcional) Verificar que exista al menos un usuario ACTIVO con ese rol (excepto ADMIN)
            if (rolUp != "ADMIN")
            {
                var rolLower = rolUp.ToLower();
                bool hayRolActivo = _context.Usuarios
                    .Any(u => u.Rol != null && u.Rol.ToLower() == rolLower && u.Activo);

                if (!hayRolActivo)
                {
                    ViewBag.Error = $"Tu rol '{rolUp}' fue desactivado por el administrador.";
                    return View();
                }
            }

            // Guardar sesión (rol siempre en MAYÚSCULAS)
            HttpContext.Session.SetInt32("UsuarioId", usuario.Id);
            HttpContext.Session.SetString("Nombre", usuario.Nombre ?? string.Empty);
            HttpContext.Session.SetString("Correo", usuario.Correo ?? string.Empty);
            HttpContext.Session.SetString("Rol", rolUp);

            // Redirección según rol (fallback a Docente para roles nuevos)
            switch (rolUp)
            {
                case "ADMIN":
                    return RedirectToAction("Index", "Admin");

                case "DOCENTE":
                    return RedirectToAction("Inicio", "Docente");

                default:
                    // Permite que otros roles compartan el panel de Docente.
                    // Si prefieres bloquear, cambia por ReturnRolDesconocido().
                    return RedirectToAction("Inicio", "Docente");
            }
        }

        private IActionResult ReturnRolDesconocido()
        {
            ViewBag.Error = "Rol desconocido o no autorizado.";
            return View("Index");
        }

        // POST: /Login/Logout
        [HttpPost]
        [ValidateAntiForgeryToken]
        public IActionResult Logout()
        {
            HttpContext.Session.Clear();
            TempData["Mensaje"] = "Has cerrado sesión correctamente.";
            return RedirectToAction("Index", "Login");
        }

        // GET: /Login/Logout (opcional)
        [HttpGet]
        public IActionResult LogoutGet()
        {
            HttpContext.Session.Clear();
            return RedirectToAction("Index", "Login");
        }
    }
}
