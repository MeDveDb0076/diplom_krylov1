using System.Data;
using Microsoft.Data.SqlClient;
using TaskManager.Models;

namespace TaskManager.Data.Repositories
{
    /// <summary>
    /// Репозиторий для работы с комментариями (ADO.NET)
    /// </summary>
    public interface ICommentRepository
    {
        Task<IEnumerable<Comment>> GetByTaskIdAsync(int taskId);
        Task<Comment?> GetByIdAsync(int id);
        Task<int> CreateAsync(Comment comment);
        Task<bool> DeleteAsync(int id);
        Task<bool> IsAuthorOrAdminAsync(int commentId, int userId, bool isAdmin);
    }

    public class CommentRepository : ICommentRepository
    {
        private readonly DbConnectionFactory _dbFactory;

        public CommentRepository(DbConnectionFactory dbFactory)
        {
            _dbFactory = dbFactory;
        }

        public async Task<IEnumerable<Comment>> GetByTaskIdAsync(int taskId)
        {
            var comments = new List<Comment>();

            using var connection = _dbFactory.CreateConnection();
            await connection.OpenAsync();

            var sql = @"
                SELECT c.[Код], c.[КодЗадачи], c.[КодПользователя], c.[Текст], 
                       c.[ДатаСоздания], c.[IsDeleted],
                       u.[Имя] as UserName
                FROM [dbo].[Комментарий] c
                LEFT JOIN [dbo].[Пользователь] u ON c.[КодПользователя] = u.[Код]
                WHERE c.[КодЗадачи] = @TaskId AND c.[IsDeleted] = 0
                ORDER BY c.[ДатаСоздания] ASC";

            using var command = new SqlCommand(sql, connection);
            command.Parameters.AddWithValue("@TaskId", taskId);

            using var reader = await command.ExecuteReaderAsync();
            while (await reader.ReadAsync())
            {
                comments.Add(MapComment(reader));
            }

            return comments;
        }

        public async Task<Comment?> GetByIdAsync(int id)
        {
            using var connection = _dbFactory.CreateConnection();
            await connection.OpenAsync();

            var sql = @"
                SELECT c.[Код], c.[КодЗадачи], c.[КодПользователя], c.[Текст], 
                       c.[ДатаСоздания], c.[IsDeleted]
                FROM [dbo].[Комментарий] c
                WHERE c.[Код] = @Id AND c.[IsDeleted] = 0";

            using var command = new SqlCommand(sql, connection);
            command.Parameters.AddWithValue("@Id", id);

            using var reader = await command.ExecuteReaderAsync();
            if (await reader.ReadAsync())
            {
                return MapComment(reader);
            }

            return null;
        }

        public async Task<int> CreateAsync(Comment comment)
        {
            using var connection = _dbFactory.CreateConnection();
            await connection.OpenAsync();

            var sql = @"
                INSERT INTO [dbo].[Комментарий] ([КодЗадачи], [КодПользователя], [Текст], [ДатаСоздания])
                OUTPUT INSERTED.[Код]
                VALUES (@TaskId, @UserId, @Text, GETDATE())";

            using var command = new SqlCommand(sql, connection);
            command.Parameters.AddWithValue("@TaskId", comment.TaskId);
            command.Parameters.AddWithValue("@UserId", comment.UserId);
            command.Parameters.AddWithValue("@Text", comment.Text);

            var result = await command.ExecuteScalarAsync();
            return result != null ? Convert.ToInt32(result) : -1;
        }

        public async Task<bool> DeleteAsync(int id)
        {
            using var connection = _dbFactory.CreateConnection();
            await connection.OpenAsync();

            var sql = "UPDATE [dbo].[Комментарий] SET [IsDeleted] = 1 WHERE [Код] = @Id";

            using var command = new SqlCommand(sql, connection);
            command.Parameters.AddWithValue("@Id", id);

            var rowsAffected = await command.ExecuteNonQueryAsync();
            return rowsAffected > 0;
        }

        public async Task<bool> IsAuthorOrAdminAsync(int commentId, int userId, bool isAdmin)
        {
            // Администратор может удалять любые комментарии
            if (isAdmin)
            {
                return true;
            }

            using var connection = _dbFactory.CreateConnection();
            await connection.OpenAsync();

            var sql = "SELECT COUNT(*) FROM [dbo].[Комментарий] WHERE [Код] = @Id AND [КодПользователя] = @UserId AND [IsDeleted] = 0";

            using var command = new SqlCommand(sql, connection);
            command.Parameters.AddWithValue("@Id", commentId);
            command.Parameters.AddWithValue("@UserId", userId);

            var result = await command.ExecuteScalarAsync();
            return result != null && Convert.ToInt32(result) > 0;
        }

        private static Comment MapComment(IDataReader reader)
        {
            return new Comment
            {
                Id = reader.GetInt32(0),
                TaskId = reader.GetInt32(1),
                UserId = reader.GetInt32(2),
                Text = reader.GetString(3),
                CreatedAt = reader.GetDateTime(4),
                IsDeleted = reader.GetBoolean(5),
                User = reader.GetOrdinal("UserName") >= 0 
                    ? new User { Name = reader.GetString(reader.GetOrdinal("UserName")) } 
                    : null
            };
        }
    }
}
