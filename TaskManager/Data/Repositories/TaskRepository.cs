using System.Data;
using Microsoft.Data.SqlClient;
using TaskManager.Models;

namespace TaskManager.Data.Repositories
{
    /// <summary>
    /// Репозиторий для работы с задачами (ADO.NET)
    /// </summary>
    public interface ITaskRepository
    {
        Task<IEnumerable<TaskItem>> GetAllAsync(int page = 1, int pageSize = 20, 
            string? statusFilter = null, int? projectFilter = null);
        Task<TaskItem?> GetByIdAsync(int id);
        Task<int> CreateAsync(TaskItem task);
        Task<bool> UpdateAsync(TaskItem task);
        Task<bool> DeleteAsync(int id);
        Task<bool> UpdateStatusAsync(int taskId, string newStatus, int userId);
        Task<IEnumerable<TaskItem>> GetByProjectAsync(int projectId);
        Task<IEnumerable<TaskItem>> GetByAssigneeAsync(int assigneeId);
        Task<int> GetTotalCountAsync(string? statusFilter = null, int? projectFilter = null);
        Task<bool> ValidateStatusTransitionAsync(string currentStatus, string newStatus, int? assigneeId);
    }

    public class TaskRepository : ITaskRepository
    {
        private readonly DbConnectionFactory _dbFactory;

        public TaskRepository(DbConnectionFactory dbFactory)
        {
            _dbFactory = dbFactory;
        }

        public async Task<IEnumerable<TaskItem>> GetAllAsync(int page = 1, int pageSize = 20, 
            string? statusFilter = null, int? projectFilter = null)
        {
            var tasks = new List<TaskItem>();
            var offset = (page - 1) * pageSize;

            using var connection = _dbFactory.CreateConnection();
            await connection.OpenAsync();

            var sql = @"
                SELECT t.[Код], t.[КодПроекта], t.[КодИсполнителя], t.[НаименованиеСтатуса],
                       t.[Название], t.[Описание], t.[ДатаОкончания], t.[Приоритет],
                       t.[CreatedAt], t.[UpdatedAt], t.[IsDeleted],
                       p.[Название] as ProjectTitle,
                       u.[Имя] as AssigneeName, u.[Email] as AssigneeEmail
                FROM [dbo].[Задача] t
                LEFT JOIN [dbo].[Проект] p ON t.[КодПроекта] = p.[Код]
                LEFT JOIN [dbo].[Пользователь] u ON t.[КодИсполнителя] = u.[Код]
                WHERE t.[IsDeleted] = 0";

            var parameters = new List<SqlParameter>();

            if (!string.IsNullOrEmpty(statusFilter))
            {
                sql += " AND t.[НаименованиеСтатуса] = @StatusFilter";
                parameters.Add(new SqlParameter("@StatusFilter", statusFilter));
            }

            if (projectFilter.HasValue)
            {
                sql += " AND t.[КодПроекта] = @ProjectFilter";
                parameters.Add(new SqlParameter("@ProjectFilter", projectFilter.Value));
            }

            sql += " ORDER BY t.[Приоритет] DESC, t.[CreatedAt] DESC OFFSET @Offset ROWS FETCH NEXT @PageSize ROWS ONLY";
            parameters.Add(new SqlParameter("@Offset", offset));
            parameters.Add(new SqlParameter("@PageSize", pageSize));

            using var command = new SqlCommand(sql, connection);
            command.Parameters.AddRange(parameters.ToArray());

            using var reader = await command.ExecuteReaderAsync();
            while (await reader.ReadAsync())
            {
                tasks.Add(MapTaskItem(reader));
            }

            return tasks;
        }

        public async Task<TaskItem?> GetByIdAsync(int id)
        {
            using var connection = _dbFactory.CreateConnection();
            await connection.OpenAsync();

            var sql = @"
                SELECT t.[Код], t.[КодПроекта], t.[КодИсполнителя], t.[НаименованиеСтатуса],
                       t.[Название], t.[Описание], t.[ДатаОкончания], t.[Приоритет],
                       t.[CreatedAt], t.[UpdatedAt], t.[IsDeleted]
                FROM [dbo].[Задача] t
                WHERE t.[Код] = @Id AND t.[IsDeleted] = 0";

            using var command = new SqlCommand(sql, connection);
            command.Parameters.AddWithValue("@Id", id);

            using var reader = await command.ExecuteReaderAsync();
            if (await reader.ReadAsync())
            {
                return MapTaskItem(reader);
            }

            return null;
        }

        public async Task<int> CreateAsync(TaskItem task)
        {
            using var connection = _dbFactory.CreateConnection();
            await connection.OpenAsync();

            var sql = @"
                INSERT INTO [dbo].[Задача] 
                    ([КодПроекта], [КодИсполнителя], [НаименованиеСтатуса], [Название], 
                     [Описание], [ДатаОкончания], [Приоритет], [CreatedAt])
                OUTPUT INSERTED.[Код]
                VALUES 
                    (@ProjectId, @AssigneeId, @StatusName, @Title, 
                     @Description, @DueDate, @Priority, GETDATE())";

            using var command = new SqlCommand(sql, connection);
            AddTaskParameters(command, task);

            var result = await command.ExecuteScalarAsync();
            return result != null ? Convert.ToInt32(result) : -1;
        }

        public async Task<bool> UpdateAsync(TaskItem task)
        {
            using var connection = _dbFactory.CreateConnection();
            await connection.OpenAsync();

            var sql = @"
                UPDATE [dbo].[Задача]
                SET [КодПроекта] = @ProjectId,
                    [КодИсполнителя] = @AssigneeId,
                    [НаименованиеСтатуса] = @StatusName,
                    [Название] = @Title,
                    [Описание] = @Description,
                    [ДатаОкончания] = @DueDate,
                    [Приоритет] = @Priority,
                    [UpdatedAt] = GETDATE()
                WHERE [Код] = @Id";

            using var command = new SqlCommand(sql, connection);
            command.Parameters.AddWithValue("@Id", task.Id);
            AddTaskParameters(command, task);

            var rowsAffected = await command.ExecuteNonQueryAsync();
            return rowsAffected > 0;
        }

        public async Task<bool> DeleteAsync(int id)
        {
            using var connection = _dbFactory.CreateConnection();
            await connection.OpenAsync();

            // Мягкое удаление
            var sql = "UPDATE [dbo].[Задача] SET [IsDeleted] = 1, [UpdatedAt] = GETDATE() WHERE [Код] = @Id";

            using var command = new SqlCommand(sql, connection);
            command.Parameters.AddWithValue("@Id", id);

            var rowsAffected = await command.ExecuteNonQueryAsync();
            return rowsAffected > 0;
        }

        public async Task<bool> UpdateStatusAsync(int taskId, string newStatus, int userId)
        {
            using var connection = _dbFactory.CreateConnection();
            await connection.OpenAsync();

            using var transaction = connection.BeginTransaction();

            try
            {
                // Получаем текущий статус и исполнителя
                var getCurrentSql = "SELECT [НаименованиеСтатуса], [КодИсполнителя] FROM [dbo].[Задача] WHERE [Код] = @Id";
                
                using var getCommand = new SqlCommand(getCurrentSql, connection, transaction);
                getCommand.Parameters.AddWithValue("@Id", taskId);
                
                using var reader = await getCommand.ExecuteReaderAsync();
                if (!await reader.ReadAsync())
                {
                    return false;
                }

                var oldStatus = reader.GetString(0);
                var assigneeId = reader.IsDBNull(1) ? (int?)null : reader.GetInt32(1);
                reader.Close();

                // Проверяем валидность перехода
                if (!await ValidateStatusTransitionAsync(oldStatus, newStatus, assigneeId))
                {
                    return false;
                }

                // Обновляем статус
                var updateSql = @"
                    UPDATE [dbo].[Задача]
                    SET [НаименованиеСтатуса] = @NewStatus,
                        [UpdatedAt] = GETDATE()
                    WHERE [Код] = @Id";

                using var updateCommand = new SqlCommand(updateSql, connection, transaction);
                updateCommand.Parameters.AddWithValue("@NewStatus", newStatus);
                updateCommand.Parameters.AddWithValue("@Id", taskId);

                await updateCommand.ExecuteNonQueryAsync();

                // Логируем изменение в аудит
                var auditSql = @"
                    INSERT INTO [dbo].[Аудит] ([КодЗадачи], [КодПользователя], [Действие], [СтароеЗначение], [НовоеЗначение], [ДатаСоздания])
                    VALUES (@TaskId, @UserId, @Action, @OldValue, @NewValue, GETDATE())";

                using var auditCommand = new SqlCommand(auditSql, connection, transaction);
                auditCommand.Parameters.AddWithValue("@TaskId", taskId);
                auditCommand.Parameters.AddWithValue("@UserId", userId);
                auditCommand.Parameters.AddWithValue("@Action", "ChangeStatus");
                auditCommand.Parameters.AddWithValue("@OldValue", oldStatus);
                auditCommand.Parameters.AddWithValue("@NewValue", newStatus);

                await auditCommand.ExecuteNonQueryAsync();

                transaction.Commit();
                return true;
            }
            catch
            {
                transaction.Rollback();
                throw;
            }
        }

        public async Task<IEnumerable<TaskItem>> GetByProjectAsync(int projectId)
        {
            using var connection = _dbFactory.CreateConnection();
            await connection.OpenAsync();

            var sql = @"
                SELECT t.[Код], t.[КодПроекта], t.[КодИсполнителя], t.[НаименованиеСтатуса],
                       t.[Название], t.[Описание], t.[ДатаОкончания], t.[Приоритет],
                       t.[CreatedAt], t.[UpdatedAt], t.[IsDeleted]
                FROM [dbo].[Задача] t
                WHERE t.[КодПроекта] = @ProjectId AND t.[IsDeleted] = 0
                ORDER BY t.[Приоритет] DESC, t.[CreatedAt] DESC";

            using var command = new SqlCommand(sql, connection);
            command.Parameters.AddWithValue("@ProjectId", projectId);

            var tasks = new List<TaskItem>();
            using var reader = await command.ExecuteReaderAsync();
            while (await reader.ReadAsync())
            {
                tasks.Add(MapTaskItem(reader));
            }

            return tasks;
        }

        public async Task<IEnumerable<TaskItem>> GetByAssigneeAsync(int assigneeId)
        {
            using var connection = _dbFactory.CreateConnection();
            await connection.OpenAsync();

            var sql = @"
                SELECT t.[Код], t.[КодПроекта], t.[КодИсполнителя], t.[НаименованиеСтатуса],
                       t.[Название], t.[Описание], t.[ДатаОкончания], t.[Приоритет],
                       t.[CreatedAt], t.[UpdatedAt], t.[IsDeleted]
                FROM [dbo].[Задача] t
                WHERE t.[КодИсполнителя] = @AssigneeId AND t.[IsDeleted] = 0
                ORDER BY t.[Приоритет] DESC, t.[ДатаОкончания] ASC";

            using var command = new SqlCommand(sql, connection);
            command.Parameters.AddWithValue("@AssigneeId", assigneeId);

            var tasks = new List<TaskItem>();
            using var reader = await command.ExecuteReaderAsync();
            while (await reader.ReadAsync())
            {
                tasks.Add(MapTaskItem(reader));
            }

            return tasks;
        }

        public async Task<int> GetTotalCountAsync(string? statusFilter = null, int? projectFilter = null)
        {
            using var connection = _dbFactory.CreateConnection();
            await connection.OpenAsync();

            var sql = "SELECT COUNT(*) FROM [dbo].[Задача] WHERE [IsDeleted] = 0";

            var parameters = new List<SqlParameter>();

            if (!string.IsNullOrEmpty(statusFilter))
            {
                sql += " AND [НаименованиеСтатуса] = @StatusFilter";
                parameters.Add(new SqlParameter("@StatusFilter", statusFilter));
            }

            if (projectFilter.HasValue)
            {
                sql += " AND [КодПроекта] = @ProjectFilter";
                parameters.Add(new SqlParameter("@ProjectFilter", projectFilter.Value));
            }

            using var command = new SqlCommand(sql, connection);
            if (parameters.Count > 0)
            {
                command.Parameters.AddRange(parameters.ToArray());
            }

            var result = await command.ExecuteScalarAsync();
            return result != null ? Convert.ToInt32(result) : 0;
        }

        public async Task<bool> ValidateStatusTransitionAsync(string currentStatus, string newStatus, int? assigneeId)
        {
            // Запрещены переходы из "Завершено" в любой другой статус
            if (currentStatus == "Завершено" && currentStatus != newStatus)
            {
                return false;
            }

            // Запрещен переход из "На проверке" в "К выполнению"
            if (currentStatus == "На проверке" && newStatus == "К выполнению")
            {
                return false;
            }

            // Задача не может быть переведена в "В работе" без назначения исполнителя
            if (newStatus == "В работе" && !assigneeId.HasValue)
            {
                return false;
            }

            // Допустимые переходы:
            // «К выполнению» → «В работе» → «На проверке» → «Завершено»
            var validTransitions = new Dictionary<string, List<string>>
            {
                { "К выполнению", new List<string> { "К выполнению", "В работе" } },
                { "В работе", new List<string> { "В работе", "На проверке", "К выполнению" } },
                { "На проверке", new List<string> { "На проверке", "Завершено", "В работе" } },
                { "Завершено", new List<string> { "Завершено" } }
            };

            if (validTransitions.TryGetValue(currentStatus, out var allowedStatuses))
            {
                return allowedStatuses.Contains(newStatus);
            }

            return false;
        }

        private static TaskItem MapTaskItem(IDataReader reader)
        {
            return new TaskItem
            {
                Id = reader.GetInt32(0),
                ProjectId = reader.GetInt32(1),
                AssigneeId = reader.IsDBNull(2) ? null : reader.GetInt32(2),
                StatusName = reader.GetString(3),
                Title = reader.GetString(4),
                Description = reader.IsDBNull(5) ? null : reader.GetString(5),
                DueDate = reader.IsDBNull(6) ? null : reader.GetDateTime(6),
                Priority = reader.GetInt32(7),
                CreatedAt = reader.GetDateTime(8),
                UpdatedAt = reader.IsDBNull(9) ? null : reader.GetDateTime(9),
                IsDeleted = reader.GetBoolean(10),
                Project = reader.GetOrdinal("ProjectTitle") >= 0 
                    ? new Project { Title = reader.GetString(reader.GetOrdinal("ProjectTitle")) } 
                    : null,
                Assignee = reader.GetOrdinal("AssigneeName") >= 0 
                    ? new User { Name = reader.GetString(reader.GetOrdinal("AssigneeName")), Email = reader.GetString(reader.GetOrdinal("AssigneeEmail")) } 
                    : null
            };
        }

        private static void AddTaskParameters(SqlCommand command, TaskItem task)
        {
            command.Parameters.AddWithValue("@ProjectId", task.ProjectId);
            command.Parameters.AddWithValue("@AssigneeId", task.AssigneeId ?? (object)DBNull.Value);
            command.Parameters.AddWithValue("@StatusName", task.StatusName);
            command.Parameters.AddWithValue("@Title", task.Title);
            command.Parameters.AddWithValue("@Description", string.IsNullOrEmpty(task.Description) ? (object)DBNull.Value : task.Description);
            command.Parameters.AddWithValue("@DueDate", task.DueDate ?? (object)DBNull.Value);
            command.Parameters.AddWithValue("@Priority", task.Priority);
        }
    }
}
