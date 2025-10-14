using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Mvc;
using SchoolSite.Data;
using SchoolSite.Services;

namespace SchoolSite.Controllers
{
    [Authorize(Roles = "Admin")]
    public class UsersController : Controller
    {
        private readonly UserManager<ApplicationUser> _userMgr;
        private readonly RoleManager<IdentityRole> _roleMgr;
        private readonly IEmailService _email;

        public UsersController(UserManager<ApplicationUser> userMgr, RoleManager<IdentityRole> roleMgr, IEmailService email)
        {
            _userMgr = userMgr;
            _roleMgr = roleMgr;
            _email = email;
        }

       public async Task<IActionResult> Index()
{
    var users = _userMgr.Users.ToList();
    var rolesMap = new Dictionary<string, string>();

    foreach (var u in users)
    {
        var roles = await _userMgr.GetRolesAsync(u);
        rolesMap[u.Id] = roles.FirstOrDefault() ?? "";
    }

    ViewBag.UserRoles = rolesMap;                          // userId -> rol
    ViewBag.AllRoles = _roleMgr.Roles.Select(r => r.Name).ToList(); // ["Admin","Staff","Student"]
    return View(users);
}


        [HttpPost]
        public async Task<IActionResult> Invite(string email, string fullName, string roleName)
        {
            if (string.IsNullOrWhiteSpace(email) || string.IsNullOrWhiteSpace(roleName))
                return RedirectToAction(nameof(Index));

            if (!await _roleMgr.RoleExistsAsync(roleName))
                return RedirectToAction(nameof(Index));

            var existing = await _userMgr.FindByEmailAsync(email);
            if (existing != null) return RedirectToAction(nameof(Index));

            var tempPass = $"Tmp{Guid.NewGuid():N}!";
            var user = new ApplicationUser { UserName = email, Email = email, FullName = fullName, IsActive = true };
            var res = await _userMgr.CreateAsync(user, tempPass);
            if (res.Succeeded)
            {
                await _userMgr.AddToRoleAsync(user, roleName);
                await _email.SendAsync(email, "Acceso SchoolSite",
                    $"<p>Hola {fullName ?? email},</p><p>Tu cuenta ha sido creada.</p><p><b>Usuario:</b> {email}<br/><b>Contraseña temporal:</b> {tempPass}</p><p>Por seguridad, cámbiala al ingresar.</p>");
            }
            return RedirectToAction(nameof(Index));
        }

        [HttpPost]
        public async Task<IActionResult> ToggleActive(string userId)
        {
            var user = await _userMgr.FindByIdAsync(userId);
            if (user != null)
            {
                user.IsActive = !user.IsActive;
                await _userMgr.UpdateAsync(user);
            }
            return RedirectToAction(nameof(Index));
        }

        [HttpPost]
        public async Task<IActionResult> BulkDelete(string[] userIds)
        {
            foreach (var id in userIds)
            {
                var user = await _userMgr.FindByIdAsync(id);
                if (user != null) await _userMgr.DeleteAsync(user);
            }
            return RedirectToAction(nameof(Index));
        }

        [HttpPost]
        public async Task<IActionResult> ChangeRole(string userId, string roleName)
        {
            var user = await _userMgr.FindByIdAsync(userId);
            if (user == null || !await _roleMgr.RoleExistsAsync(roleName))
                return RedirectToAction(nameof(Index));

            var currentRoles = await _userMgr.GetRolesAsync(user);
            await _userMgr.RemoveFromRolesAsync(user, currentRoles);
            await _userMgr.AddToRoleAsync(user, roleName);
            return RedirectToAction(nameof(Index));
        }
    }
}
