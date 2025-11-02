using Microsoft.AspNetCore.Mvc;
using ProyectoLuisa.Data;
using ProyectoLuisa.Models;
using ProyectoLuisa.Services;
using System.Security.Cryptography;
using System.Text;

namespace ProyectoLuisa.Controllers
{
    public class AccountController : Controller
    {
        private readonly ApplicationDbContext _context;
        private readonly EmailService _emailService;

        public AccountController(ApplicationDbContext context, EmailService emailService)
        {
            _context = context;
            _emailService = emailService;
        }

        // ============================================================
        // 🔐 Utilidad: Hash de contraseña
        // ============================================================
        private static string HashPassword(string plain)
        {
            return Convert.ToBase64String(SHA256.HashData(Encoding.UTF8.GetBytes(plain)));
        }

        // ============================================================
        // 📨 Activar cuenta (cuando el admin invita a un docente)
        // ============================================================
        [HttpGet]
        public IActionResult ActivarCuenta(string email)
        {
            ViewBag.Email = email;
            return View();
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> ActivarCuenta(string email, string nuevaContrasena)
        {
            var user = _context.Usuarios.FirstOrDefault(u => u.Correo == email);
            if (user == null) return NotFound();

            user.ContrasenaHash = HashPassword(nuevaContrasena);
            user.Activo = true;

            await _context.SaveChangesAsync();

            TempData["Mensaje"] = "Cuenta activada correctamente. Ya puedes iniciar sesión.";
            return RedirectToAction("Index", "Login");
        }

        // ============================================================
        // 🔁 Recuperar contraseña (GET formulario)
        // ============================================================
        [HttpGet]
        public IActionResult Recuperar() => View();

        // ============================================================
        // 🔁 Recuperar contraseña (POST genera token + envía email)
        // ============================================================
        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> Recuperar(string correo)
        {
            var user = _context.Usuarios.FirstOrDefault(u => u.Correo == correo);
            if (user == null)
            {
                ViewBag.Error = "No se encontró una cuenta con ese correo.";
                return View(); // vuelve a /Views/Account/Recuperar.cshtml
            }

            // Limpia tokens expirados
            _context.PasswordResetTokens.RemoveRange(
                _context.PasswordResetTokens.Where(t => t.Expira < DateTime.UtcNow));

            // Crea token válido por 1 hora
            string token = Guid.NewGuid().ToString();
            var newToken = new PasswordResetToken
            {
                Correo = correo,
                Token = token,
                Expira = DateTime.UtcNow.AddHours(1)
            };
            _context.PasswordResetTokens.Add(newToken);
            await _context.SaveChangesAsync();

            // Enlace absoluto para el correo
            string link = Url.Action("Restablecer", "Account", new { token }, Request.Scheme);

            // Contenido del correo
            string html = $@"
                <div style='font-family:Arial,sans-serif;max-width:600px;margin:auto;padding:20px;border:1px solid #ddd;border-radius:8px;'>
                    <h2 style='color:#0d6efd;margin:0 0 8px;'>Recuperación de Contraseña</h2>
                    <p>Has solicitado restablecer tu contraseña.</p>
                    <p>Haz clic en el siguiente botón para establecer una nueva:</p>
                    <a href='{link}' style='display:inline-block;margin:10px 0;background:#198754;color:white;padding:10px 20px;border-radius:5px;text-decoration:none;'>
                        Restablecer Contraseña
                    </a>
                    <p style='color:#555'>Este enlace expirará en 1 hora.</p>
                </div>";

            await _emailService.EnviarCorreoAsync(correo, "Recuperación de Contraseña", html);

            // ✅ Redirige al Login con mensaje (no intenta abrir /Views/Account/Index.cshtml)
            TempData["Mensaje"] = "Te enviamos un enlace de recuperación.";
            return RedirectToAction("Index", "Login");
        }

        // ============================================================
        // 🧷 Restablecer (GET) – muestra formulario si el token es válido
        // ============================================================
        [HttpGet]
        public IActionResult Restablecer(string token)
        {
            if (string.IsNullOrWhiteSpace(token))
                return View("TokenExpirado");

            var tokenData = _context.PasswordResetTokens
                .FirstOrDefault(t => t.Token == token && t.Expira > DateTime.UtcNow);

            if (tokenData == null)
                return View("TokenExpirado");

            ViewBag.Token = token;
            return View(); // /Views/Account/Restablecer.cshtml
        }

        // ============================================================
        // 🧷 Restablecer (POST) – guarda nueva contraseña y elimina token
        // ============================================================
        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> Restablecer(string token, string nuevaContrasena)
        {
            var tokenData = _context.PasswordResetTokens
                .FirstOrDefault(t => t.Token == token && t.Expira > DateTime.UtcNow);

            if (tokenData == null)
                return View("TokenExpirado");

            var user = _context.Usuarios.FirstOrDefault(u => u.Correo == tokenData.Correo);
            if (user == null)
            {
                ViewBag.Error = "Usuario no encontrado.";
                ViewBag.Token = token; // por si quieres volver a mostrar el form
                return View();
            }

            // Guardar nueva contraseña (hash)
            user.ContrasenaHash = HashPassword(nuevaContrasena);

            // Eliminar token usado
            _context.PasswordResetTokens.Remove(tokenData);
            await _context.SaveChangesAsync();

            // Redirige al login con confirmación
            TempData["Mensaje"] = "Tu contraseña fue actualizada. Ya puedes iniciar sesión.";
            return RedirectToAction("Index", "Login");

            // (Si prefieres página dedicada)
            // return View("ConfirmacionCambio");
        }
    }
}
