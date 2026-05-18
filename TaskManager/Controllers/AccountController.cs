using Microsoft.AspNetCore.Mvc;
using TaskManager.Services;
using TaskManager.Models;

namespace TaskManager.Controllers
{
    /// <summary>
    /// Контроллер для управления аутентификацией
    /// </summary>
    public class AccountController : Controller
    {
        private readonly IAuthService _authService;

        public AccountController(IAuthService authService)
        {
            _authService = authService;
        }

        /// <summary>
        /// Страница входа
        /// GET /Account/Login
        /// </summary>
        [HttpGet]
        public IActionResult Login()
        {
            if (User.Identity?.IsAuthenticated == true)
            {
                return RedirectToAction("Index", "Task");
            }

            return View();
        }

        /// <summary>
        /// Обработка входа
        /// POST /Account/Login
        /// </summary>
        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> Login(string email, string password, string? returnUrl = null)
        {
            if (string.IsNullOrWhiteSpace(email) || string.IsNullOrWhiteSpace(password))
            {
                ModelState.AddModelError("", "Введите email и пароль");
                return View();
            }

            var user = await _authService.ValidateUserAsync(email, password);
            if (user == null)
            {
                ModelState.AddModelError("", "Неверный email или пароль");
                return View();
            }

            await _authService.SignInAsync(user);

            if (!string.IsNullOrEmpty(returnUrl) && Url.IsLocalUrl(returnUrl))
            {
                return Redirect(returnUrl);
            }

            return RedirectToAction("Index", "Task");
        }

        /// <summary>
        /// Выход из системы
        /// POST /Account/Logout
        /// </summary>
        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> Logout()
        {
            await _authService.SignOutAsync();
            return RedirectToAction("Login");
        }

        /// <summary>
        /// Страница доступа запрещен
        /// GET /Account/AccessDenied
        /// </summary>
        [HttpGet]
        public IActionResult AccessDenied()
        {
            return View();
        }
    }
}
