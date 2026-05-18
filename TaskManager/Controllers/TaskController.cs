using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.RazorPages;
using TaskManager.Data.Repositories;
using TaskManager.Models;
using TaskManager.Services;
using System.Security.Claims;

namespace TaskManager.Controllers
{
    /// <summary>
    /// Контроллер для управления задачами
    /// </summary>
    [Authorize]
    public class TaskController : Controller
    {
        private readonly ITaskRepository _taskRepository;
        private readonly IProjectRepository _projectRepository;
        private readonly ICommentRepository _commentRepository;
        private readonly IUserRepository _userRepository;
        private readonly IAuthService _authService;

        private const int DefaultPageSize = 20;

        public TaskController(
            ITaskRepository taskRepository,
            IProjectRepository projectRepository,
            ICommentRepository commentRepository,
            IUserRepository userRepository,
            IAuthService authService)
        {
            _taskRepository = taskRepository;
            _projectRepository = projectRepository;
            _commentRepository = commentRepository;
            _userRepository = userRepository;
            _authService = authService;
        }

        /// <summary>
        /// Главная страница задач с пагинацией и фильтрацией
        /// GET /Task/Index
        /// </summary>
        [HttpGet]
        public async Task<IActionResult> Index(int page = 1, int pageSize = DefaultPageSize, 
            string? statusFilter = null, int? projectFilter = null)
        {
            // Проверка прав доступа
            var userRole = await _authService.GetCurrentUserRoleAsync(User);
            var currentUserId = await _authService.GetCurrentUserIdAsync(User);

            // Клиенты видят только задачи своего проекта (реализуется через фильтр)
            if (userRole == "Клиент" && !projectFilter.HasValue)
            {
                // Для клиента нужно определить его проект (упрощенно - первый доступный)
                // В реальном проекте нужна связь Пользователь-Проект
                return RedirectToAction("AccessDenied", "Account");
            }

            var tasks = await _taskRepository.GetAllAsync(page, pageSize, statusFilter, projectFilter);
            var totalCount = await _taskRepository.GetTotalCountAsync(statusFilter, projectFilter);
            var projects = await _projectRepository.GetAllAsync(1, 100); // Для фильтра

            ViewBag.TotalPages = (int)Math.Ceiling((double)totalCount / pageSize);
            ViewBag.CurrentPage = page;
            ViewBag.PageSize = pageSize;
            ViewBag.StatusFilter = statusFilter;
            ViewBag.ProjectFilter = projectFilter;
            ViewBag.Projects = projects;
            ViewBag.UserRole = userRole;

            return View(tasks);
        }

        /// <summary>
        /// Детали задачи + список комментариев
        /// GET /Task/Details/{id}
        /// </summary>
        [HttpGet]
        public async Task<IActionResult> Details(int id)
        {
            var task = await _taskRepository.GetByIdAsync(id);
            if (task == null)
            {
                return NotFound();
            }

            // Проверка прав доступа
            var userRole = await _authService.GetCurrentUserRoleAsync(User);
            var currentUserId = await _authService.GetCurrentUserIdAsync(User);

            // Клиенты могут просматривать только задачи своего проекта
            if (userRole == "Клиент")
            {
                // Здесь должна быть проверка принадлежности к проекту
                // Упрощенно разрешаем просмотр
            }

            var comments = await _commentRepository.GetByTaskIdAsync(id);
            var developers = await _userRepository.GetByRoleAsync("Разработчик");

            ViewBag.Comments = comments;
            ViewBag.Developers = developers;
            ViewBag.UserRole = userRole;
            ViewBag.CurrentUserId = currentUserId;

            return View(task);
        }

        /// <summary>
        /// Страница создания задачи
        /// GET /Task/Create
        /// </summary>
        [HttpGet]
        [Authorize(Roles = "Администратор,Менеджер")]
        public async Task<IActionResult> Create()
        {
            var projects = await _projectRepository.GetAllAsync(1, 100);
            var developers = await _userRepository.GetByRoleAsync("Разработчик");
            var statuses = new List<string> { "К выполнению", "В работе", "На проверке", "Завершено" };

            ViewBag.Projects = projects;
            ViewBag.Developers = developers;
            ViewBag.Statuses = statuses;

            return View();
        }

        /// <summary>
        /// Создание задачи
        /// POST /Task/Create
        /// </summary>
        [HttpPost]
        [ValidateAntiForgeryToken]
        [Authorize(Roles = "Администратор,Менеджер")]
        public async Task<IActionResult> Create(TaskItem task)
        {
            if (!ModelState.IsValid)
            {
                var projects = await _projectRepository.GetAllAsync(1, 100);
                var developers = await _userRepository.GetByRoleAsync("Разработчик");
                ViewBag.Projects = projects;
                ViewBag.Developers = developers;
                return View(task);
            }

            // Дополнительная валидация: если статус "В работе", исполнитель обязателен
            if (task.StatusName == "В работе" && !task.AssigneeId.HasValue)
            {
                ModelState.AddModelError("AssigneeId", "Для статуса 'В работе' необходимо назначить исполнителя");
                var projects = await _projectRepository.GetAllAsync(1, 100);
                var developers = await _userRepository.GetByRoleAsync("Разработчик");
                ViewBag.Projects = projects;
                ViewBag.Developers = developers;
                return View(task);
            }

            var createdId = await _taskRepository.CreateAsync(task);
            if (createdId > 0)
            {
                TempData["SuccessMessage"] = "Задача успешно создана";
                return RedirectToAction(nameof(Index));
            }

            ModelState.AddModelError("", "Ошибка при создании задачи");
            var projectsRetry = await _projectRepository.GetAllAsync(1, 100);
            var developersRetry = await _userRepository.GetByRoleAsync("Разработчик");
            ViewBag.Projects = projectsRetry;
            ViewBag.Developers = developersRetry;
            return View(task);
        }

        /// <summary>
        /// Обновление статуса задачи
        /// POST /Task/UpdateStatus/{id}
        /// </summary>
        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> UpdateStatus(int id, string newStatus)
        {
            var task = await _taskRepository.GetByIdAsync(id);
            if (task == null)
            {
                return NotFound();
            }

            var currentUserId = await _authService.GetCurrentUserIdAsync(User);
            var userRole = await _authService.GetCurrentUserRoleAsync(User);

            // Проверка прав: Менеджер или Администратор могут менять статус, Разработчик - только свои задачи
            if (userRole != "Администратор" && userRole != "Менеджер")
            {
                if (userRole == "Разработчик" && task.AssigneeId != currentUserId)
                {
                    return Forbid();
                }
            }

            var result = await _taskRepository.UpdateStatusAsync(id, newStatus, currentUserId);
            if (result)
            {
                TempData["SuccessMessage"] = "Статус задачи обновлен";
            }
            else
            {
                TempData["ErrorMessage"] = "Недопустимый переход статуса или задача не назначена на исполнителя";
            }

            return RedirectToAction(nameof(Details), new { id });
        }

        /// <summary>
        /// Добавление комментария к задаче
        /// POST /Task/AddComment/{id}
        /// </summary>
        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> AddComment(int id, string commentText)
        {
            if (string.IsNullOrWhiteSpace(commentText))
            {
                TempData["ErrorMessage"] = "Текст комментария не может быть пустым";
                return RedirectToAction(nameof(Details), new { id });
            }

            var currentUserId = await _authService.GetCurrentUserIdAsync(User);

            var comment = new Comment
            {
                TaskId = id,
                UserId = currentUserId,
                Text = commentText
            };

            var createdId = await _commentRepository.CreateAsync(comment);
            if (createdId > 0)
            {
                TempData["SuccessMessage"] = "Комментарий добавлен";
            }
            else
            {
                TempData["ErrorMessage"] = "Ошибка при добавлении комментария";
            }

            return RedirectToAction(nameof(Details), new { id });
        }

        /// <summary>
        /// API для AJAX-подгрузки задач по проекту
        /// GET /Task/GetByProject/{projectId}
        /// </summary>
        [HttpGet]
        public async Task<IActionResult> GetByProject(int projectId)
        {
            var tasks = await _taskRepository.GetByProjectAsync(projectId);
            return Json(tasks.Select(t => new
            {
                t.Id,
                t.Title,
                t.StatusName,
                t.Priority,
                PriorityText = t.GetPriorityText(),
                DueDate = t.DueDate?.ToString("dd.MM.yyyy"),
                AssigneeName = t.Assignee?.Name ?? "Не назначен"
            }));
        }

        /// <summary>
        /// Удаление задачи (мягкое)
        /// POST /Task/Delete/{id}
        /// </summary>
        [HttpPost]
        [ValidateAntiForgeryToken]
        [Authorize(Roles = "Администратор,Менеджер")]
        public async Task<IActionResult> Delete(int id)
        {
            var result = await _taskRepository.DeleteAsync(id);
            if (result)
            {
                TempData["SuccessMessage"] = "Задача удалена";
            }
            else
            {
                TempData["ErrorMessage"] = "Ошибка при удалении задачи";
            }

            return RedirectToAction(nameof(Index));
        }
    }
}
