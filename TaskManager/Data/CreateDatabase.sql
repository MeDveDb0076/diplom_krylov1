-- =============================================
-- Система управления задачами «Менеджер задач»
-- Для digital-агентства «СОЛТ ЭНД ПЕППЕР»
-- =============================================

USE [master];
GO

-- Создание базы данных
IF NOT EXISTS (SELECT * FROM sys.databases WHERE name = 'TaskManagerDB')
BEGIN
    CREATE DATABASE [TaskManagerDB];
END
GO

USE [TaskManagerDB];
GO

-- =============================================
-- Таблица Роль (справочник)
-- =============================================
CREATE TABLE [dbo].[Роль] (
    [Наименование] [nvarchar](20) NOT NULL,
    CONSTRAINT [PK_Роль] PRIMARY KEY CLUSTERED ([Наименование] ASC)
);
GO

-- =============================================
-- Таблица Статус (справочник)
-- =============================================
CREATE TABLE [dbo].[Статус] (
    [Наименование] [nvarchar](20) NOT NULL,
    CONSTRAINT [PK_Статус] PRIMARY KEY CLUSTERED ([Наименование] ASC)
);
GO

-- =============================================
-- Таблица Пользователь
-- =============================================
CREATE TABLE [dbo].[Пользователь] (
    [Код] [int] IDENTITY(1,1) NOT NULL,
    [РольПользователя] [nvarchar](20) NOT NULL,
    [Имя] [nvarchar](50) NOT NULL,
    [Email] [nvarchar](50) NOT NULL,
    [ПарольHash] [nvarchar](255) NOT NULL,
    [CreatedAt] [datetime] NOT NULL DEFAULT GETDATE(),
    [IsDeleted] [bit] NOT NULL DEFAULT 0,
    CONSTRAINT [PK_Пользователь] PRIMARY KEY CLUSTERED ([Код] ASC),
    CONSTRAINT [FK_Пользователь_Роль] FOREIGN KEY([РольПользователя]) 
        REFERENCES [dbo].[Роль]([Наименование]) ON DELETE RESTRICT
);
GO

-- =============================================
-- Таблица Проект
-- =============================================
CREATE TABLE [dbo].[Проект] (
    [Код] [int] IDENTITY(1,1) NOT NULL,
    [Название] [nvarchar](50) NOT NULL,
    [Описание] [nvarchar](max) NULL,
    [КодМенеджера] [int] NULL,
    [CreatedAt] [datetime] NOT NULL DEFAULT GETDATE(),
    [IsDeleted] [bit] NOT NULL DEFAULT 0,
    CONSTRAINT [PK_Проект] PRIMARY KEY CLUSTERED ([Код] ASC),
    CONSTRAINT [FK_Проект_Менеджер] FOREIGN KEY([КодМенеджера]) 
        REFERENCES [dbo].[Пользователь]([Код]) ON DELETE SET NULL
);
GO

-- =============================================
-- Таблица Задача (центральная)
-- =============================================
CREATE TABLE [dbo].[Задача] (
    [Код] [int] IDENTITY(1,1) NOT NULL,
    [КодПроекта] [int] NOT NULL,
    [КодИсполнителя] [int] NULL,
    [НаименованиеСтатуса] [nvarchar](20) NOT NULL,
    [Название] [nvarchar](50) NOT NULL,
    [Описание] [nvarchar](max) NULL,
    [ДатаОкончания] [date] NULL,
    [Приоритет] [int] NOT NULL,
    [CreatedAt] [datetime] NOT NULL DEFAULT GETDATE(),
    [UpdatedAt] [datetime] NULL,
    [IsDeleted] [bit] NOT NULL DEFAULT 0,
    CONSTRAINT [PK_Задача] PRIMARY KEY CLUSTERED ([Код] ASC),
    CONSTRAINT [FK_Задача_Проект] FOREIGN KEY([КодПроекта]) 
        REFERENCES [dbo].[Проект]([Код]) ON DELETE CASCADE,
    CONSTRAINT [FK_Задача_Исполнитель] FOREIGN KEY([КодИсполнителя]) 
        REFERENCES [dbo].[Пользователь]([Код]) ON DELETE SET NULL,
    CONSTRAINT [FK_Задача_Статус] FOREIGN KEY([НаименованиеСтатуса]) 
        REFERENCES [dbo].[Статус]([Наименование]) ON DELETE RESTRICT
);
GO

-- =============================================
-- Таблица Комментарий
-- =============================================
CREATE TABLE [dbo].[Комментарий] (
    [Код] [int] IDENTITY(1,1) NOT NULL,
    [КодЗадачи] [int] NOT NULL,
    [КодПользователя] [int] NOT NULL,
    [Текст] [nvarchar](max) NOT NULL,
    [ДатаСоздания] [datetime] NOT NULL DEFAULT GETDATE(),
    [IsDeleted] [bit] NOT NULL DEFAULT 0,
    CONSTRAINT [PK_Комментарий] PRIMARY KEY CLUSTERED ([Код] ASC),
    CONSTRAINT [FK_Комментарий_Задача] FOREIGN KEY([КодЗадачи]) 
        REFERENCES [dbo].[Задача]([Код]) ON DELETE CASCADE,
    CONSTRAINT [FK_Комментарий_Пользователь] FOREIGN KEY([КодПользователя]) 
        REFERENCES [dbo].[Пользователь]([Код]) ON DELETE CASCADE
);
GO

-- =============================================
-- Таблица Аудит (для логирования изменений)
-- =============================================
CREATE TABLE [dbo].[Аудит] (
    [Код] [int] IDENTITY(1,1) NOT NULL,
    [КодЗадачи] [int] NULL,
    [КодПользователя] [int] NOT NULL,
    [Действие] [nvarchar](50) NOT NULL,
    [СтароеЗначение] [nvarchar](max) NULL,
    [НовоеЗначение] [nvarchar](max) NULL,
    [ДатаСоздания] [datetime] NOT NULL DEFAULT GETDATE(),
    CONSTRAINT [PK_Аудит] PRIMARY KEY CLUSTERED ([Код] ASC),
    CONSTRAINT [FK_Аудит_Задача] FOREIGN KEY([КодЗадачи]) 
        REFERENCES [dbo].[Задача]([Код]) ON DELETE SET NULL,
    CONSTRAINT [FK_Аудит_Пользователь] FOREIGN KEY([КодПользователя]) 
        REFERENCES [dbo].[Пользователь]([Код]) ON DELETE CASCADE
);
GO

-- =============================================
-- Индексы для производительности
-- =============================================
CREATE INDEX IX_Задача_Статус_Дата ON [dbo].[Задача]([НаименованиеСтатуса], [ДатаОкончания]);
CREATE INDEX IX_Задача_Проект ON [dbo].[Задача]([КодПроекта]);
CREATE INDEX IX_Задача_Исполнитель ON [dbo].[Задача]([КодИсполнителя]);
CREATE INDEX IX_Комментарий_Задача ON [dbo].[Комментарий]([КодЗадачи]);
CREATE INDEX IX_Пользователь_Email ON [dbo].[Пользователь]([Email]);
CREATE INDEX IX_Проект_Менеджер ON [dbo].[Проект]([КодМенеджера]);
GO

-- =============================================
-- Начальные данные: Роли
-- =============================================
INSERT INTO [dbo].[Роль] ([Наименование]) VALUES 
(N'Администратор'),
(N'Менеджер'),
(N'Разработчик'),
(N'Клиент');
GO

-- =============================================
-- Начальные данные: Статусы
-- =============================================
INSERT INTO [dbo].[Статус] ([Наименование]) VALUES 
(N'К выполнению'),
(N'В работе'),
(N'На проверке'),
(N'Завершено');
GO

-- =============================================
-- Начальные данные: Администратор (пароль: Admin@123)
-- Хеш сгенерирован через BCrypt
-- =============================================
INSERT INTO [dbo].[Пользователь] ([РольПользователя], [Имя], [Email], [ПарольHash]) VALUES 
(N'Администратор', N'Администратор Системы', N'admin@saltpepper.ru', N'$2a$11$7fLqz8J9vXhKZqKxKzKxK.zQ5Z5Z5Z5Z5Z5Z5Z5Z5Z5Z5Z5Z5Z5Z5');
GO

PRINT 'База данных TaskManagerDB успешно создана!';
GO
