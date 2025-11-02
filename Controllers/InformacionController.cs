using Microsoft.AspNetCore.Mvc;
using ProyectoLuisa.Data;
using ProyectoLuisa.Models;
using System.Linq;

namespace ProyectoLuisa.Controllers
{
    public class InformacionController : Controller
    {
        private readonly ApplicationDbContext _context;

        public InformacionController(ApplicationDbContext context)
        {
            _context = context;
        }

        // -------- ADMIN (CRUD simple) --------
        // Vista de administración (formulario)
        public IActionResult Index()
        {
            var info = _context.InformacionInstitucional.FirstOrDefault();
            if (info == null)
            {
                info = new InformacionInstitucional();
                _context.InformacionInstitucional.Add(info);
                _context.SaveChanges();
            }
            return View(info);
        }

        // Guarda los cambios del formulario admin
        [HttpPost]
        [ValidateAntiForgeryToken]
        public IActionResult Guardar([Bind("Id,Mision,Vision,Historia,Telefono,Correo,Direccion,LogoUrl,FooterTexto")] InformacionInstitucional model)
        {
            if (!ModelState.IsValid)
                return View("Index", model);

            var info = _context.InformacionInstitucional.FirstOrDefault();
            if (info == null)
            {
                _context.InformacionInstitucional.Add(model);
            }
            else
            {
                info.Mision      = model.Mision;
                info.Vision      = model.Vision;
                info.Historia    = model.Historia; // ✅ reemplaza Valores por Historia
                info.Telefono    = model.Telefono;
                info.Correo      = model.Correo;
                info.Direccion   = model.Direccion;
                info.LogoUrl     = model.LogoUrl;
                info.FooterTexto = model.FooterTexto;

                _context.InformacionInstitucional.Update(info);
            }

            _context.SaveChanges();
            TempData["Mensaje"] = "Información institucional actualizada correctamente.";
            return RedirectToAction(nameof(Index));
        }

        // -------- PÚBLICA (solo lectura) --------
        // Página pública para el botón "Conocer más"
        public IActionResult Public()
        {
            var info = _context.InformacionInstitucional.FirstOrDefault();
            return View(info);
        }
    }
}
