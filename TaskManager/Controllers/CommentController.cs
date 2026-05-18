using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using TaskManager.Data.Repositories;
using TaskManager.Services;

namespace TaskManager.Controllers
{
    /// <summary>
    /// Контроллер для управления комментариями
    /// </summary>
    [Authorize]
    public class CommentController : Controller
    {
        private readonly ICommentRepository _commentRepository;
        private readonly IAuthService _authService;

        public CommentController(ICommentRepository commentRepository, IAuthService authService)
        {
            _commentRepository = commentRepository;
            _authService = authService;
        }

        /// <summary>
        /// Удаление комментария (мягкое)
        /// POST /Comment/Delete/{id}
        /// </summary>
        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> Delete(int id, int taskId)
        {
            var currentUserId = await _authService.GetCurrentUserIdAsync(User);
            var userRole = await _authService.GetCurrentUserRoleAsync(User);

            // Проверка прав: автор или администратор
            bool isAuthorized = await _commentRepository.IsAuthorOrAdminAsync(id, currentUserId, userRole == "Администратор");
            
            if (!isAuthorized)
            {
                TempData["ErrorMessage"] = "У вас нет прав на удаление этого комментария";
                return RedirectToAction("Details", "Task", new { id = taskId });
            }

            var result = await _commentRepository.DeleteAsync(id);
            if (result)
            {
                TempData["SuccessMessage"] = "Комментарий удален";
            }
            else
            {
                TempData["ErrorMessage"] = "Ошибка при удалении комментария";
            }

            return RedirectToAction("Details", "Task", new { id = taskId });
        }
    }
}
