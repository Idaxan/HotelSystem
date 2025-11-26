using Microsoft.AspNetCore.Authentication;
using Microsoft.AspNetCore.Authentication.Cookies;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using System.Security.Claims;
using HotelSystem.Models;
using HotelSystem.Models.ViewModels;

namespace HotelSystem.Controllers
{
    public class AccountController : Controller
    {
        private readonly HotelSystemContext _context;

        public AccountController(HotelSystemContext context)
        {
            _context = context;
        }

        // GET: /Account/Register
        [HttpGet]
        public IActionResult Register()
        {
            if (User.Identity.IsAuthenticated)
            {
                return RedirectToAction("Index", "Guest");
            }
            return View();
        }

        // POST: /Account/Register
        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> Register(RegisterViewModel model)
        {
            if (ModelState.IsValid)
            {
                // 1. CHECK UNIQUE USERNAME
                if (await _context.Users.AnyAsync(u => u.Username == model.Username))
                {
                    ModelState.AddModelError("Username", "This username is already taken.");
                    return View(model);
                }

                // 2. CHECK UNIQUE DOCUMENT ID (Crucial for your DB schema)
                // Your DB requires Document_ID to be unique. We cannot have duplicates.
                if (!string.IsNullOrEmpty(model.DocumentId) &&
                    await _context.Users.AnyAsync(u => u.DocumentId == model.DocumentId))
                {
                    ModelState.AddModelError("DocumentId", "This Document ID is already registered.");
                    return View(model);
                }

                // 3. GET 'GUEST' ROLE
                // We force "Guest" role. Admin roles must be created internally.
                var guestRole = await _context.Roles.FirstOrDefaultAsync(r => r.RoleName == "Guest");

                if (guestRole == null)
                {
                    // Auto-fix: Create Guest role if it doesn't exist yet
                    guestRole = new Role { RoleName = "Guest", RoleDescription = "Standard Customer" };
                    _context.Roles.Add(guestRole);
                    await _context.SaveChangesAsync();
                }

                // 4. CREATE USER
                var user = new User
                {
                    FirstName = model.FirstName,
                    LastName = model.LastName,
                    Email = model.Email,
                    Phone = model.Phone,
                    Username = model.Username,
                    Password = model.Password, // In production: Use a Hasher here!
                    DocumentId = model.DocumentId, // Required by your DB Index
                    RoleId = guestRole.RoleId,
                    CreatedAt = DateTime.Now
                };

                _context.Add(user);
                await _context.SaveChangesAsync();

                // 5. SUCCESS
                TempData["SuccessMessage"] = "Account created! You can now log in.";
                return RedirectToAction("Login");
            }

            // If we got here, the form data was invalid (e.g. missing fields)
            return View(model);
        }

        // GET: /Account/Login
        [HttpGet]
        public IActionResult Login(string? returnUrl = null)
        {
            ViewData["ReturnUrl"] = returnUrl;
            return View();
        }

        // POST: /Account/Login
        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> Login(LoginViewModel model, string? returnUrl = null)
        {
            if (ModelState.IsValid)
            {
                var user = await _context.Users
                    .Include(u => u.Role)
                    .FirstOrDefaultAsync(u => u.Username == model.Username && u.Password == model.Password);

                if (user != null)
                {
                    var claims = new List<Claim>
                    {
                        new Claim(ClaimTypes.Name, user.Username),
                        new Claim(ClaimTypes.NameIdentifier, user.UserId.ToString()),
                        new Claim(ClaimTypes.Role, user.Role?.RoleName ?? "Guest"),
                        new Claim("FullName", $"{user.FirstName} {user.LastName}")
                    };

                    var claimsIdentity = new ClaimsIdentity(claims, CookieAuthenticationDefaults.AuthenticationScheme);
                    var authProperties = new AuthenticationProperties { IsPersistent = false };

                    await HttpContext.SignInAsync(
                        CookieAuthenticationDefaults.AuthenticationScheme,
                        new ClaimsPrincipal(claimsIdentity),
                        authProperties);

                    if (!string.IsNullOrEmpty(returnUrl) && Url.IsLocalUrl(returnUrl))
                        return Redirect(returnUrl);

                    return user.Role?.RoleName == "Admin"
                        ? RedirectToAction("Index", "Home")
                        : RedirectToAction("Index", "Guest");
                }

                ModelState.AddModelError("", "Invalid username or password.");
            }
            return View(model);
        }

        // GET: /Account/Logout
        public async Task<IActionResult> Logout()
        {
            await HttpContext.SignOutAsync(CookieAuthenticationDefaults.AuthenticationScheme);
            return RedirectToAction("Login");
        }

        public IActionResult AccessDenied()
        {
            TempData["ErrorMessage"] = "Access Denied.";
            return RedirectToAction("Index", "Guest");
        }
    }
}