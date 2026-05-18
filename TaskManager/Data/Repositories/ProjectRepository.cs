using System.Data;
using Microsoft.Data.SqlClient;
using TaskManager.Models;

namespace TaskManager.Data.Repositories
{
    /// <summary>
    /// Репозиторий для работы с проектами (ADO.NET)
    /// </summary>
    public interface IProjectRepository
    {
        Task<IEnumerable<Project>> GetAllAsync(int page = 1, int pageSize = 20);
        Task<Project?> GetByIdAsync(int id);
        Task<int> CreateAsync(Project project);
        Task<bool> UpdateAsync(Project project);
        Task<bool> DeleteAsync(int id);
        Task<int> GetTotalCountAsync();
    }

    public class ProjectRepository : IProjectRepository
    {
        private readonly DbConnectionFactory _dbFactory;

        public ProjectRepository(DbConnectionFactory dbFactory)
        {
            _dbFactory = dbFactory;
        }

        public async Task<IEnumerable<Project>> GetAllAsync(int page = 1, int pageSize = 20)
        {
            var projects = new List<Project>();
            var offset = (page - 1) * pageSize;

            using var connection = _dbFactory.CreateConnection();
            await connection.OpenAsync();

            var sql = @"
                SELECT p.[Код], p.[Название], p.[Описание], p.[КодМенеджера], 
                       p.[CreatedAt], p.[IsDeleted],
                       u.[Имя] as ManagerName
                FROM [dbo].[Проект] p
                LEFT JOIN [dbo].[Пользователь] u ON p.[КодМенеджера] = u.[Код]
                WHERE p.[IsDeleted] = 0
                ORDER BY p.[CreatedAt] DESC OFFSET @Offset ROWS FETCH NEXT @PageSize ROWS ONLY";

            using var command = new SqlCommand(sql, connection);
            command.Parameters.AddWithValue("@Offset", offset);
            command.Parameters.AddWithValue("@PageSize", pageSize);

            using var reader = await command.ExecuteReaderAsync();
            while (await reader.ReadAsync())
            {
                projects.Add(MapProject(reader));
            }

            return projects;
        }

        public async Task<Project?> GetByIdAsync(int id)
        {
            using var connection = _dbFactory.CreateConnection();
            await connection.OpenAsync();

            var sql = @"
                SELECT p.[Код], p.[Название], p.[Описание], p.[КодМенеджера], 
                       p.[CreatedAt], p.[IsDeleted]
                FROM [dbo].[Проект] p
                WHERE p.[Код] = @Id AND p.[IsDeleted] = 0";

            using var command = new SqlCommand(sql, connection);
            command.Parameters.AddWithValue("@Id", id);

            using var reader = await command.ExecuteReaderAsync();
            if (await reader.ReadAsync())
            {
                return MapProject(reader);
            }

            return null;
        }

        public async Task<int> CreateAsync(Project project)
        {
            using var connection = _dbFactory.CreateConnection();
            await connection.OpenAsync();

            var sql = @"
                INSERT INTO [dbo].[Проект] ([Название], [Описание], [КодМенеджера], [CreatedAt])
                OUTPUT INSERTED.[Код]
                VALUES (@Title, @Description, @ManagerId, GETDATE())";

            using var command = new SqlCommand(sql, connection);
            command.Parameters.AddWithValue("@Title", project.Title);
            command.Parameters.AddWithValue("@Description", string.IsNullOrEmpty(project.Description) ? (object)DBNull.Value : project.Description);
            command.Parameters.AddWithValue("@ManagerId", project.ManagerId ?? (object)DBNull.Value);

            var result = await command.ExecuteScalarAsync();
            return result != null ? Convert.ToInt32(result) : -1;
        }

        public async Task<bool> UpdateAsync(Project project)
        {
            using var connection = _dbFactory.CreateConnection();
            await connection.OpenAsync();

            var sql = @"
                UPDATE [dbo].[Проект]
                SET [Название] = @Title,
                    [Описание] = @Description,
                    [КодМенеджера] = @ManagerId
                WHERE [Код] = @Id";

            using var command = new SqlCommand(sql, connection);
            command.Parameters.AddWithValue("@Id", project.Id);
            command.Parameters.AddWithValue("@Title", project.Title);
            command.Parameters.AddWithValue("@Description", string.IsNullOrEmpty(project.Description) ? (object)DBNull.Value : project.Description);
            command.Parameters.AddWithValue("@ManagerId", project.ManagerId ?? (object)DBNull.Value);

            var rowsAffected = await command.ExecuteNonQueryAsync();
            return rowsAffected > 0;
        }

        public async Task<bool> DeleteAsync(int id)
        {
            using var connection = _dbFactory.CreateConnection();
            await connection.OpenAsync();

            var sql = "UPDATE [dbo].[Проект] SET [IsDeleted] = 1 WHERE [Код] = @Id";

            using var command = new SqlCommand(sql, connection);
            command.Parameters.AddWithValue("@Id", id);

            var rowsAffected = await command.ExecuteNonQueryAsync();
            return rowsAffected > 0;
        }

        public async Task<int> GetTotalCountAsync()
        {
            using var connection = _dbFactory.CreateConnection();
            await connection.OpenAsync();

            var sql = "SELECT COUNT(*) FROM [dbo].[Проект] WHERE [IsDeleted] = 0";

            using var command = new SqlCommand(sql, connection);
            var result = await command.ExecuteScalarAsync();
            return result != null ? Convert.ToInt32(result) : 0;
        }

        private static Project MapProject(IDataReader reader)
        {
            return new Project
            {
                Id = reader.GetInt32(0),
                Title = reader.GetString(1),
                Description = reader.IsDBNull(2) ? null : reader.GetString(2),
                ManagerId = reader.IsDBNull(3) ? null : reader.GetInt32(3),
                CreatedAt = reader.GetDateTime(4),
                IsDeleted = reader.GetBoolean(5),
                Manager = reader.GetOrdinal("ManagerName") >= 0 
                    ? new User { Name = reader.GetString(reader.GetOrdinal("ManagerName")) } 
                    : null
            };
        }
    }
}
