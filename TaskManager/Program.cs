using System.Text;
using Microsoft.AspNetCore.Authentication.Cookies;
using TaskManager.Data;
using TaskManager.Data.Repositories;
using TaskManager.Services;

var builder = WebApplication.CreateBuilder(args);

// =============================================
// Конфигурация сервисов
// =============================================

// Добавление контроллеров и представлений
builder.Services.AddControllersWithViews();

// Регистрация DbConnectionFactory как Singleton
builder.Services.AddSingleton<DbConnectionFactory>(sp => DbConnectionFactory.Instance);

// Регистрация репозиториев
builder.Services.AddScoped<IUserRepository, UserRepository>();
builder.Services.AddScoped<IProjectRepository, ProjectRepository>();
builder.Services.AddScoped<ITaskRepository, TaskRepository>();
builder.Services.AddScoped<ICommentRepository, CommentRepository>();

// Регистрация сервисов
builder.Services.AddScoped<IAuthService, AuthService>();
builder.Services.AddHttpContextAccessor();

// Настройка аутентификации через Cookie
builder.Services.AddAuthentication(CookieAuthenticationDefaults.AuthenticationScheme)
    .AddCookie(options =>
    {
        options.LoginPath = "/Account/Login";
        options.LogoutPath = "/Account/Logout";
        options.AccessDeniedPath = "/Account/AccessDenied";
        options.ExpireTimeSpan = TimeSpan.FromHours(8);
        options.SlidingExpiration = true;
        options.Cookie.Name = "TaskManagerAuth";
        options.Cookie.SameSite = SameSiteMode.Lax;
    });

// Настройка авторизации
builder.Services.AddAuthorization(options =>
{
    options.AddPolicy("AdminOnly", policy => policy.RequireRole("Администратор"));
    options.AddPolicy("ManagerOrAdmin", policy => policy.RequireRole("Менеджер", "Администратор"));
});

// Serilog (упрощённая конфигурация для файла)
// В реальном проекте: builder.Host.UseSerilog((ctx, lc) => lc.WriteToFile(...))

var app = builder.Build();

// =============================================
// Конвейер обработки запросов
// =============================================

if (!app.Environment.IsDevelopment())
{
    app.UseExceptionHandler("/Home/Error");
    app.UseHsts();
}

app.UseHttpsRedirection();
app.UseStaticFiles();

app.UseRouting();

// Аутентификация и авторизация
app.UseAuthentication();
app.UseAuthorization();

// Маршрутизация
app.MapControllerRoute(
    name: "default",
    pattern: "{controller=Account}/{action=Login}/{id?}");

app.Run();
