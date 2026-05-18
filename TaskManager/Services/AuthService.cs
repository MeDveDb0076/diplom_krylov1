using System.Security.Claims;
using Microsoft.AspNetCore.Authentication;
using Microsoft.AspNetCore.Authentication.Cookies;
using TaskManager.Data.Repositories;
using TaskManager.Models;

namespace TaskManager.Services
{
    /// <summary>
    /// Сервис аутентификации пользователей
    /// </summary>
    public interface IAuthService
    {
        Task<User?> ValidateUserAsync(string email, string password);
        Task SignInAsync(User user);
        Task SignOutAsync();
        Task<int> GetCurrentUserIdAsync(ClaimsPrincipal user);
        Task<string?> GetCurrentUserRoleAsync(ClaimsPrincipal user);
        bool IsInRole(ClaimsPrincipal user, string role);
    }

    public class AuthService : IAuthService
    {
        private readonly IUserRepository _userRepository;
        private readonly IHttpContextAccessor _httpContextAccessor;

        public AuthService(IUserRepository userRepository, IHttpContextAccessor httpContextAccessor)
        {
            _userRepository = userRepository;
            _httpContextAccessor = httpContextAccessor;
        }

        public async Task<User?> ValidateUserAsync(string email, string password)
        {
            var user = await _userRepository.GetByEmailAsync(email);
            if (user == null)
            {
                return null;
            }

            // Проверка пароля с использованием BCrypt
            if (!BCrypt.Net.BCrypt.Verify(password, user.PasswordHash))
            {
                return null;
            }

            return user;
        }

        public async Task SignInAsync(User user)
        {
            var claims = new List<Claim>
            {
                new Claim(ClaimTypes.NameIdentifier, user.Id.ToString()),
                new Claim(ClaimTypes.Name, user.Name),
                new Claim(ClaimTypes.Email, user.Email),
                new Claim("Role", user.RoleName)
            };

            var claimsIdentity = new ClaimsIdentity(claims, CookieAuthenticationDefaults.AuthenticationScheme);
            var claimsPrincipal = new ClaimsPrincipal(claimsIdentity);

            var httpContext = _httpContextAccessor.HttpContext;
            if (httpContext != null)
            {
                await httpContext.SignInAsync(CookieAuthenticationDefaults.AuthenticationScheme, claimsPrincipal);
            }
        }

        public async Task SignOutAsync()
        {
            var httpContext = _httpContextAccessor.HttpContext;
            if (httpContext != null)
            {
                await httpContext.SignOutAsync(CookieAuthenticationDefaults.AuthenticationScheme);
            }
        }

        public async Task<int> GetCurrentUserIdAsync(ClaimsPrincipal user)
        {
            var userIdClaim = user.FindFirst(ClaimTypes.NameIdentifier);
            if (userIdClaim != null && int.TryParse(userIdClaim.Value, out int userId))
            {
                return userId;
            }

            // Если нет в claims, пробуем получить из БД по email
            var emailClaim = user.FindFirst(ClaimTypes.Email);
            if (emailClaim != null)
            {
                var dbUser = await _userRepository.GetByEmailAsync(emailClaim.Value);
                if (dbUser != null)
                {
                    return dbUser.Id;
                }
            }

            return -1;
        }

        public async Task<string?> GetCurrentUserRoleAsync(ClaimsPrincipal user)
        {
            var roleClaim = user.FindFirst("Role");
            if (roleClaim != null)
            {
                return roleClaim.Value;
            }

            // Если нет в claims, пробуем получить из БД
            var userId = await GetCurrentUserIdAsync(user);
            if (userId > 0)
            {
                return await _userRepository.GetUserRoleAsync(userId);
            }

            return null;
        }

        public bool IsInRole(ClaimsPrincipal user, string role)
        {
            return user.IsInRole(role);
        }
    }
}
