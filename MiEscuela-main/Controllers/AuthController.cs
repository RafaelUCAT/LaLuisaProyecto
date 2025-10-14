using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Mvc;
using SchoolSite.Data;

public class AuthController : Controller
{
    private readonly SignInManager<ApplicationUser> _signIn;
    private readonly UserManager<ApplicationUser> _users;

    public AuthController(SignInManager<ApplicationUser> signIn, UserManager<ApplicationUser> users)
    { _signIn = signIn; _users = users; }

    [HttpGet] public IActionResult Login() => View();

    [HttpPost]
    public async Task<IActionResult> Login(string email, string password)
    {
        var user = await _users.FindByEmailAsync(email);
        if (user == null || !user.IsActive)
        { ModelState.AddModelError("", "Credenciales inválidas o usuario inactivo."); return View(); }

        var ok = await _signIn.PasswordSignInAsync(user, password, true, false);
        if (!ok.Succeeded)
        { ModelState.AddModelError("", "Correo o contraseña incorrectos."); return View(); }

        return RedirectToAction("Index", "Admin");
    }

    public async Task<IActionResult> Logout()
    { await _signIn.SignOutAsync(); return RedirectToAction("Index","Home"); }

    public IActionResult Denied() => View();
}
