# Система управления задачами «Менеджер задач»
## Для digital-агентства «СОЛТ ЭНД ПЕППЕР»

## 📁 Структура проекта

```
TaskManager/
├── Controllers/           # Контроллеры MVC
│   ├── AccountController.cs    # Аутентификация
│   ├── TaskController.cs       # Управление задачами (CRUD)
│   ├── ProjectController.cs    # Управление проектами (CRUD)
│   └── CommentController.cs    # Управление комментариями
├── Models/                # Модели данных
│   ├── Role.cs                 # Роль (справочник)
│   ├── Status.cs               # Статус (справочник)
│   ├── User.cs                 # Пользователь
│   ├── Project.cs              # Проект
│   ├── TaskItem.cs             # Задача
│   ├── Comment.cs              # Комментарий
│   └── AuditLog.cs             # Аудит изменений
├── Views/                 # Представления Razor
│   ├── Account/
│   │   ├── Login.cshtml        # Страница входа
│   │   └── AccessDenied.cshtml # Доступ запрещён
│   ├── Task/
│   │   ├── Index.cshtml        # Список задач (с пагинацией)
│   │   ├── Details.cshtml      # Детали задачи + комментарии
│   │   └── Create.cshtml       # Создание задачи
│   ├── Project/           # (аналогично для проектов)
│   ├── Comment/           # (частичные представления)
│   └── Shared/
│       ├── _Layout.cshtml      # Основной layout
│       └── _LayoutGuest.cshtml # Layout для гостей
├── Data/                  # Работа с данными (ADO.NET)
│   ├── CreateDatabase.sql      # SQL-скрипт создания БД
│   ├── DbConnectionFactory.cs  # Singleton для подключений
│   └── Repositories/
│       ├── IUserRepository.cs  # Интерфейсы репозиториев
│       ├── ITaskRepository.cs
│       ├── IProjectRepository.cs
│       ├── ICommentRepository.cs
│       ├── UserRepository.cs   # Реализации репозиториев
│       ├── TaskRepository.cs
│       ├── ProjectRepository.cs
│       └── CommentRepository.cs
├── Services/              # Бизнес-логика
│   └── AuthService.cs          # Сервис аутентификации
├── wwwroot/               # Статические файлы
│   ├── css/
│   ├── js/
│   └── images/
├── Program.cs             # Точка входа, конфигурация
├── appsettings.json       # Конфигурация приложения
└── TaskManager.csproj     # Файл проекта .NET 8
```

## 🔹 Технологический стек

- **Backend**: C#, ASP.NET Core 8, MVC
- **Data Access**: ADO.NET (без EF Core)
- **СУБД**: Microsoft SQL Server
- **Аутентификация**: Cookie-based, BCrypt
- **Логирование**: Serilog

## 🔹 Роли и права доступа

| Роль | Доступ |
|------|--------|
| Администратор | Полный доступ, управление пользователями |
| Менеджер | Создание проектов/задач, назначение исполнителей |
| Разработчик | Просмотр назначенных задач, обновление статуса, комментарии |
| Клиент | Только чтение (просмотр задач своего проекта) |

## 🔹 Быстрый старт

### 1. Создание базы данных
```sql
-- Выполнить скрипт Data/CreateDatabase.sql в SQL Server Management Studio
```

### 2. Настройка подключения
Отредактировать `appsettings.json`:
```json
"ConnectionStrings": {
  "DefaultConnection": "Server=localhost;Database=TaskManagerDB;Trusted_Connection=True;"
}
```

### 3. Запуск приложения
```bash
cd TaskManager
dotnet restore
dotnet run
```

### 4. Вход в систему
- URL: http://localhost:5000/Account/Login
- Логин: admin@saltpepper.ru
- Пароль: Admin@123

## 🔹 Основные возможности

- ✅ CRUD операции для задач, проектов, комментариев
- ✅ Пагинация (20/50/100 записей)
- ✅ Фильтрация по статусу и проекту
- ✅ Валидация переходов статусов
- ✅ Мягкое удаление (IsDeleted)
- ✅ Аудит изменений
- ✅ Адаптивная вёрстка (Bootstrap 5)
- ✅ Защита от SQL-инъекций (параметризованные запросы)
- ✅ Авторизация через [Authorize(Roles="...")]

## 🔹 Бизнес-правила

1. **Переходы статусов**: «К выполнению» → «В работе» → «На проверке» → «Завершено»
2. **Запрещены переходы**: из «Завершено» в любой статус; из «На проверке» в «К выполнению»
3. **Назначение исполнителя**: обязательно для статуса «В работе»
4. **Удаление комментариев**: только автор или Администратор
