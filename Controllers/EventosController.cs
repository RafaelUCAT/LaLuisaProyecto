using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Http;
using ProyectoLuisa.Data;
using ProyectoLuisa.Models;

namespace ProyectoLuisa.Controllers
{
    public class EventosController : Controller
    {
        private readonly ApplicationDbContext _context;
        private readonly IWebHostEnvironment _env;

        public EventosController(ApplicationDbContext context, IWebHostEnvironment env)
        {
            _context = context;
            _env = env;
        }

        // ================= Helpers de sesión / permisos =================
        private string RolUp() => (HttpContext.Session.GetString("Rol") ?? string.Empty).ToUpperInvariant();
        private bool PuedeCRUD()
        {
            var rol = RolUp();
            return rol == "DOCENTE" || rol == "ADMIN";
        }
        private IActionResult Denegado() => View("~/Views/Shared/AccesoDenegado.cshtml");

        // ------------------------------------------------------------------
        // LISTADO PÚBLICO
        // ------------------------------------------------------------------
        public IActionResult Index()
        {
            ViewBag.Info = _context.InformacionInstitucional.FirstOrDefault();

            var eventos = _context.Eventos
                .Where(e => e.Publicado)
                .OrderByDescending(e => e.Fecha)
                .ToList();

            return View(eventos);
        }

        // ------------------------------------------------------------------
        // CREAR
        // ------------------------------------------------------------------
        [HttpGet]
        public IActionResult Crear()
        {
            if (!PuedeCRUD()) return Denegado();

            ViewBag.Info = _context.InformacionInstitucional.FirstOrDefault();
            return View();
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        public IActionResult Crear(Evento model, IFormFile? Imagen)
        {
            if (!PuedeCRUD()) return Denegado();

            // Normaliza a fecha (sin hora) y valida que no sea pasada
            model.Fecha = model.Fecha.Date;
            if (model.Fecha < DateTime.Today)
                ModelState.AddModelError(nameof(model.Fecha), "La fecha no puede ser anterior a hoy.");

            if (!ModelState.IsValid)
            {
                ViewBag.Info = _context.InformacionInstitucional.FirstOrDefault();
                return View(model);
            }

            // 📸 Guardar imagen si se sube
            if (Imagen != null && Imagen.Length > 0)
            {
                string carpeta = Path.Combine(_env.WebRootPath, "uploads/eventos");
                Directory.CreateDirectory(carpeta);

                string fileName = Guid.NewGuid() + Path.GetExtension(Imagen.FileName);
                string filePath = Path.Combine(carpeta, fileName);

                using var stream = new FileStream(filePath, FileMode.Create);
                Imagen.CopyTo(stream);

                model.ImagenUrl = "/uploads/eventos/" + fileName;
            }

            model.DocenteId = HttpContext.Session.GetInt32("UsuarioId") ?? 0;
            _context.Eventos.Add(model);
            _context.SaveChanges();

            return RedirectToAction("Index");
        }

        // ------------------------------------------------------------------
        // EDITAR
        // ------------------------------------------------------------------
        [HttpGet]
        public IActionResult Editar(int id)
        {
            if (!PuedeCRUD()) return Denegado();

            var evento = _context.Eventos.Find(id);
            if (evento == null) return NotFound();

            ViewBag.Info = _context.InformacionInstitucional.FirstOrDefault();
            return View(evento);
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        public IActionResult Editar(Evento model, IFormFile? NuevaImagen)
        {
            if (!PuedeCRUD()) return Denegado();

            var evento = _context.Eventos.Find(model.Id);
            if (evento == null) return NotFound();

            // Validar fecha (no permitir mover a una fecha pasada)
            var fechaNormalizada = model.Fecha.Date;
            if (fechaNormalizada < DateTime.Today)
                ModelState.AddModelError(nameof(model.Fecha), "La fecha no puede ser anterior a hoy.");

            if (!ModelState.IsValid)
            {
                ViewBag.Info = _context.InformacionInstitucional.FirstOrDefault();
                return View(model);
            }

            // Actualizar campos
            evento.Titulo = model.Titulo;
            evento.Descripcion = model.Descripcion;
            evento.Fecha = fechaNormalizada;
            evento.Publicado = model.Publicado;

            // Si sube una nueva imagen, reemplazar
            if (NuevaImagen != null && NuevaImagen.Length > 0)
            {
                string carpeta = Path.Combine(_env.WebRootPath, "uploads/eventos");
                Directory.CreateDirectory(carpeta);

                string fileName = Guid.NewGuid() + Path.GetExtension(NuevaImagen.FileName);
                string filePath = Path.Combine(carpeta, fileName);

                using var stream = new FileStream(filePath, FileMode.Create);
                NuevaImagen.CopyTo(stream);

                evento.ImagenUrl = "/uploads/eventos/" + fileName;
            }

            _context.Eventos.Update(evento);
            _context.SaveChanges();

            return RedirectToAction("Index");
        }

        // ------------------------------------------------------------------
        // ELIMINAR
        // ------------------------------------------------------------------
        [HttpPost]
        [ValidateAntiForgeryToken]
        public IActionResult Eliminar(int id)
        {
            if (!PuedeCRUD()) return Denegado();

            var evento = _context.Eventos.Find(id);
            if (evento == null) return NotFound();

            _context.Eventos.Remove(evento);
            _context.SaveChanges();
            return RedirectToAction("Index");
        }
    }
}
