// File: Controllers/AccountController.cs
using System.Security.Claims;
using EventPlanner.Data;
using EventPlanner.Models.Generated;
using EventPlanner.Models.ViewModels;
using Microsoft.AspNetCore.Authentication;
using Microsoft.AspNetCore.Authentication.Cookies;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;

namespace EventPlanner.Controllers;

public class AccountController(EventPlannerDbContext db) : Controller
{
    // GET /Account/Login
    [HttpGet]
    public IActionResult Login(string? returnUrl = null)
    {
        if (User.Identity?.IsAuthenticated == true)
            return RedirectToAction("Index", "Events");

        ViewBag.ReturnUrl = returnUrl;
        return View(new LoginViewModel());
    }

    // POST /Account/Login
    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Login(
    LoginViewModel model,
    string? returnUrl = null,
    CancellationToken ct = default)
    {
        if (!ModelState.IsValid)
            return View(model);

        var user = await db.Users
            .FirstOrDefaultAsync(u => u.Login == model.Login, ct);

        if (user is null || !BCrypt.Net.BCrypt.Verify(model.Password, user.Password))
        {
            ModelState.AddModelError(string.Empty, "Неверный логин или пароль");
            return View(model);
        }

        user.LastLoginDate = DateOnly.FromDateTime(DateTime.Today);
        await db.SaveChangesAsync(ct);

        await SignInAsync(user, model.RememberMe);

        if (!string.IsNullOrEmpty(returnUrl) && Url.IsLocalUrl(returnUrl))
            return Redirect(returnUrl);

        return RedirectToAction("Index", "Events");
    }

    // GET /Account/Register
    [HttpGet]
    public IActionResult Register(string? returnUrl = null)
    {
        if (User.Identity?.IsAuthenticated == true)
            return RedirectToAction("Index", "Events");

        ViewBag.ReturnUrl = returnUrl;
        return View(new RegisterViewModel());
    }

    // POST /Account/Register
    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Register(
    RegisterViewModel model,
    CancellationToken ct = default)
    {
        if (!ModelState.IsValid)
            return View(model);

        bool loginExists = await db.Users.AnyAsync(u => u.Login == model.Login, ct);
        bool emailExists = await db.Users.AnyAsync(u => u.Email == model.Email, ct);

        if (loginExists)
            ModelState.AddModelError(nameof(model.Login), "Этот логин уже занят");
        if (emailExists)
            ModelState.AddModelError(nameof(model.Email), "Этот email уже зарегистрирован");

        if (!ModelState.IsValid)
            return View(model);

        var user = new User
        {
            Login = model.Login.Trim(),
            Email = model.Email.Trim().ToLower(),
            Password = BCrypt.Net.BCrypt.HashPassword(model.Password),
            RegistrationDate = DateOnly.FromDateTime(DateTime.Today),
            LastLoginDate = DateOnly.FromDateTime(DateTime.Today)
        };

        db.Users.Add(user);
        await db.SaveChangesAsync(ct);

        await SignInAsync(user, isPersistent: true);

        // Проверяем returnUrl из формы или query string
        var returnUrl = Request.Form["returnUrl"].ToString();
        if (string.IsNullOrEmpty(returnUrl))
            returnUrl = Request.Query["returnUrl"].ToString();

        if (!string.IsNullOrEmpty(returnUrl) && Url.IsLocalUrl(returnUrl))
            return Redirect(returnUrl);

        return RedirectToAction("Index", "Events");
    }

    // POST /Account/Logout
    [HttpPost]
    [ValidateAntiForgeryToken]
    [Authorize]
    public async Task<IActionResult> Logout()
    {
        await HttpContext.SignOutAsync(CookieAuthenticationDefaults.AuthenticationScheme);
        return RedirectToAction("Login", "Account");
    }

    // GET /Account/Profile
    [HttpGet]
    [Authorize]
    public async Task<IActionResult> Profile(CancellationToken ct)
    {
        var userId = int.Parse(
            User.FindFirstValue(ClaimTypes.NameIdentifier)!);

        var user = await db.Users.FindAsync([userId], ct);
        if (user is null) return RedirectToAction("Login");

        var vm = new ProfileViewModel
        {
            Login = user.Login,
            Email = user.Email,
            RegistrationDate = user.RegistrationDate.ToString("dd.MM.yyyy"),
            LastLoginDate = user.LastLoginDate?.ToString("dd.MM.yyyy"),
            IsPublic = user.IsPublic
        };

        return View(vm);
    }

    // POST /Account/TogglePublic
    [HttpPost]
    [Authorize]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> TogglePublic(CancellationToken ct)
    {
        var userId = int.Parse(
            User.FindFirstValue(ClaimTypes.NameIdentifier)!);

        var user = await db.Users.FindAsync([userId], ct);
        if (user is null) return RedirectToAction("Profile");

        user.IsPublic = !user.IsPublic;
        await db.SaveChangesAsync(ct);

        TempData["Success"] = user.IsPublic
            ? "Аккаунт теперь открытый — вас можно найти в поиске"
            : "Аккаунт теперь закрытый — вас не видно в поиске";

        return RedirectToAction("Profile");
    }

    // POST /Account/ChangePassword
    [HttpPost]
    [Authorize]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> ChangePassword(
        ChangePasswordViewModel model, CancellationToken ct)
    {
        var userId = int.Parse(
            User.FindFirstValue(ClaimTypes.NameIdentifier)!);

        var user = await db.Users.FindAsync([userId], ct);
        if (user is null) return RedirectToAction("Profile");

        if (!ModelState.IsValid)
        {
            TempData["PasswordError"] = "Проверьте правильность заполнения полей";
            return RedirectToAction("Profile");
        }

        if (!BCrypt.Net.BCrypt.Verify(model.CurrentPassword, user.Password))
        {
            TempData["PasswordError"] = "Текущий пароль неверен";
            return RedirectToAction("Profile");
        }

        user.Password = BCrypt.Net.BCrypt.HashPassword(model.NewPassword);
        await db.SaveChangesAsync(ct);

        TempData["Success"] = "Пароль успешно изменён";
        return RedirectToAction("Profile");
    }

    // POST /Account/ContinueAsGuest
    [HttpPost]
    [ValidateAntiForgeryToken]
    public IActionResult ContinueAsGuest()
    {
        // Просто редиректим на публичный список — гость не авторизован
        return RedirectToAction("Guest", "Events");
    }

    // ── Приватный метод: создание ClaimsPrincipal и вход ──────────
    private async System.Threading.Tasks.Task SignInAsync(User user, bool isPersistent = false)
    {
        var claims = new List<Claim>
    {
        new(ClaimTypes.NameIdentifier, user.Id.ToString()),
        new(ClaimTypes.Name,           user.Login),
        new(ClaimTypes.Email,          user.Email)
    };

        var identity = new ClaimsIdentity(
            claims, CookieAuthenticationDefaults.AuthenticationScheme);
        var principal = new ClaimsPrincipal(identity);

        await HttpContext.SignInAsync(
            CookieAuthenticationDefaults.AuthenticationScheme,
            principal,
            new AuthenticationProperties { IsPersistent = isPersistent });
    }
}