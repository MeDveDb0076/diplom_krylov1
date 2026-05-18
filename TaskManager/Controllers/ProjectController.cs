using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using TaskManager.Data.Repositories;
using TaskManager.Models;

namespace TaskManager.Controllers
{
    /// <summary>
    /// Контроллер для управления проектами
    /// </summary>
    [Authorize]
    public class ProjectController : Controller
    {
        private readonly IProjectRepository _projectRepository;
        private readonly IUserRepository _userRepository;

        private const int DefaultPageSize = 20;

        public ProjectController(IProjectRepository projectRepository, IUserRepository userRepository)
        {
            _projectRepository = projectRepository;
            _userRepository = userRepository;
        }

        /// <summary>
        /// Главная страница проектов с пагинацией
        /// GET /Project/Index
        /// </summary>
        [HttpGet]
        public async Task<IActionResult> Index(int page = 1, int pageSize = DefaultPageSize)
        {
            var projects = await _projectRepository.GetAllAsync(page, pageSize);
            var totalCount = await _projectRepository.GetTotalCountAsync();

            ViewBag.TotalPages = (int)Math.Ceiling((double)totalCount / pageSize);
            ViewBag.CurrentPage = page;
            ViewBag.PageSize = pageSize;

            return View(projects);
        }

        /// <summary>
        /// Детали проекта
        /// GET /Project/Details/{id}
        /// </summary>
        [HttpGet]
        public async Task<IActionResult> Details(int id)
        {
            var project = await _projectRepository.GetByIdAsync(id);
            if (project == null)
            {
                return NotFound();
            }

            return View(project);
        }

        /// <summary>
        /// Страница создания проекта
        /// GET /Project/Create
        /// </summary>
        [HttpGet]
        [Authorize(Roles = "Администратор,Менеджер")]
        public async Task<IActionResult> Create()
        {
            var managers = await _userRepository.GetByRoleAsync("Менеджер");
            ViewBag.Managers = managers;
            return View();
        }

        /// <summary>
        /// Создание проекта
        /// POST /Project/Create
        /// </summary>
        [HttpPost]
        [ValidateAntiForgeryToken]
        [Authorize(Roles = "Администратор,Менеджер")]
        public async Task<IActionResult> Create(Project project)
        {
            if (!ModelState.IsValid)
            {
                var managers = await _userRepository.GetByRoleAsync("Менеджер");
                ViewBag.Managers = managers;
                return View(project);
            }

            var createdId = await _projectRepository.CreateAsync(project);
            if (createdId > 0)
            {
                TempData["SuccessMessage"] = "Проект успешно создан";
                return RedirectToAction(nameof(Index));
            }

            ModelState.AddModelError("", "Ошибка при создании проекта");
            var managersRetry = await _userRepository.GetByRoleAsync("Менеджер");
            ViewBag.Managers = managersRetry;
            return View(project);
        }

        /// <summary>
        /// Страница редактирования проекта
        /// GET /Project/Edit/{id}
        /// </summary>
        [HttpGet]
        [Authorize(Roles = "Администратор,Менеджер")]
        public async Task<IActionResult> Edit(int id)
        {
            var project = await _projectRepository.GetByIdAsync(id);
            if (project == null)
            {
                return NotFound();
            }

            var managers = await _userRepository.GetByRoleAsync("Менеджер");
            ViewBag.Managers = managers;

            return View(project);
        }

        /// <summary>
        /// Обновление проекта
        /// POST /Project/Edit/{id}
        /// </summary>
        [HttpPost]
        [ValidateAntiForgeryToken]
        [Authorize(Roles = "Администратор,Менеджер")]
        public async Task<IActionResult> Edit(int id, Project project)
        {
            if (id != project.Id)
            {
                return NotFound();
            }

            if (!ModelState.IsValid)
            {
                var managers = await _userRepository.GetByRoleAsync("Менеджер");
                ViewBag.Managers = managers;
                return View(project);
            }

            var result = await _projectRepository.UpdateAsync(project);
            if (result)
            {
                TempData["SuccessMessage"] = "Проект успешно обновлен";
                return RedirectToAction(nameof(Index));
            }

            ModelState.AddModelError("", "Ошибка при обновлении проекта");
            var managersRetry = await _userRepository.GetByRoleAsync("Менеджер");
            ViewBag.Managers = managersRetry;
            return View(project);
        }

        /// <summary>
        /// Удаление проекта (мягкое)
        /// POST /Project/Delete/{id}
        /// </summary>
        [HttpPost]
        [ValidateAntiForgeryToken]
        [Authorize(Roles = "Администратор,Менеджер")]
        public async Task<IActionResult> Delete(int id)
        {
            var result = await _projectRepository.DeleteAsync(id);
            if (result)
            {
                TempData["SuccessMessage"] = "Проект удален";
            }
            else
            {
                TempData["ErrorMessage"] = "Ошибка при удалении проекта";
            }

            return RedirectToAction(nameof(Index));
        }
    }
}
