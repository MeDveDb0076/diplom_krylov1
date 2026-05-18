using System.Data;
using Microsoft.Data.SqlClient;
using TaskManager.Models;

namespace TaskManager.Data.Repositories
{
    /// <summary>
    /// Репозиторий для работы с пользователями (ADO.NET)
    /// </summary>
    public interface IUserRepository
    {
        Task<User?> GetByEmailAsync(string email);
        Task<User?> GetByIdAsync(int id);
        Task<IEnumerable<User>> GetAllAsync();
        Task<IEnumerable<User>> GetByRoleAsync(string roleName);
        Task<int> CreateAsync(User user);
        Task<bool> UpdateAsync(User user);
        Task<bool> DeleteAsync(int id);
        Task<string?> GetUserRoleAsync(int userId);
    }

    public class UserRepository : IUserRepository
    {
        private readonly DbConnectionFactory _dbFactory;

        public UserRepository(DbConnectionFactory dbFactory)
        {
            _dbFactory = dbFactory;
        }

        public async Task<User?> GetByEmailAsync(string email)
        {
            using var connection = _dbFactory.CreateConnection();
            await connection.OpenAsync();

            var sql = @"
                SELECT [Код], [РольПользователя], [Имя], [Email], [ПарольHash], 
                       [CreatedAt], [IsDeleted]
                FROM [dbo].[Пользователь]
                WHERE [Email] = @Email AND [IsDeleted] = 0";

            using var command = new SqlCommand(sql, connection);
            command.Parameters.AddWithValue("@Email", email);

            using var reader = await command.ExecuteReaderAsync();
            if (await reader.ReadAsync())
            {
                return MapUser(reader);
            }

            return null;
        }

        public async Task<User?> GetByIdAsync(int id)
        {
            using var connection = _dbFactory.CreateConnection();
            await connection.OpenAsync();

            var sql = @"
                SELECT [Код], [РольПользователя], [Имя], [Email], [ПарольHash], 
                       [CreatedAt], [IsDeleted]
                FROM [dbo].[Пользователь]
                WHERE [Код] = @Id AND [IsDeleted] = 0";

            using var command = new SqlCommand(sql, connection);
            command.Parameters.AddWithValue("@Id", id);

            using var reader = await command.ExecuteReaderAsync();
            if (await reader.ReadAsync())
            {
                return MapUser(reader);
            }

            return null;
        }

        public async Task<IEnumerable<User>> GetAllAsync()
        {
            var users = new List<User>();

            using var connection = _dbFactory.CreateConnection();
            await connection.OpenAsync();

            var sql = @"
                SELECT [Код], [РольПользователя], [Имя], [Email], [ПарольHash], 
                       [CreatedAt], [IsDeleted]
                FROM [dbo].[Пользователь]
                WHERE [IsDeleted] = 0
                ORDER BY [Имя]";

            using var command = new SqlCommand(sql, connection);
            using var reader = await command.ExecuteReaderAsync();
            while (await reader.ReadAsync())
            {
                users.Add(MapUser(reader));
            }

            return users;
        }

        public async Task<IEnumerable<User>> GetByRoleAsync(string roleName)
        {
            var users = new List<User>();

            using var connection = _dbFactory.CreateConnection();
            await connection.OpenAsync();

            var sql = @"
                SELECT [Код], [РольПользователя], [Имя], [Email], [ПарольHash], 
                       [CreatedAt], [IsDeleted]
                FROM [dbo].[Пользователь]
                WHERE [РольПользователя] = @RoleName AND [IsDeleted] = 0
                ORDER BY [Имя]";

            using var command = new SqlCommand(sql, connection);
            command.Parameters.AddWithValue("@RoleName", roleName);

            using var reader = await command.ExecuteReaderAsync();
            while (await reader.ReadAsync())
            {
                users.Add(MapUser(reader));
            }

            return users;
        }

        public async Task<int> CreateAsync(User user)
        {
            using var connection = _dbFactory.CreateConnection();
            await connection.OpenAsync();

            var sql = @"
                INSERT INTO [dbo].[Пользователь] ([РольПользователя], [Имя], [Email], [ПарольHash], [CreatedAt])
                OUTPUT INSERTED.[Код]
                VALUES (@RoleName, @Name, @Email, @PasswordHash, GETDATE())";

            using var command = new SqlCommand(sql, connection);
            command.Parameters.AddWithValue("@RoleName", user.RoleName);
            command.Parameters.AddWithValue("@Name", user.Name);
            command.Parameters.AddWithValue("@Email", user.Email);
            command.Parameters.AddWithValue("@PasswordHash", user.PasswordHash);

            var result = await command.ExecuteScalarAsync();
            return result != null ? Convert.ToInt32(result) : -1;
        }

        public async Task<bool> UpdateAsync(User user)
        {
            using var connection = _dbFactory.CreateConnection();
            await connection.OpenAsync();

            var sql = @"
                UPDATE [dbo].[Пользователь]
                SET [РольПользователя] = @RoleName,
                    [Имя] = @Name,
                    [Email] = @Email
                WHERE [Код] = @Id";

            using var command = new SqlCommand(sql, connection);
            command.Parameters.AddWithValue("@Id", user.Id);
            command.Parameters.AddWithValue("@RoleName", user.RoleName);
            command.Parameters.AddWithValue("@Name", user.Name);
            command.Parameters.AddWithValue("@Email", user.Email);

            var rowsAffected = await command.ExecuteNonQueryAsync();
            return rowsAffected > 0;
        }

        public async Task<bool> DeleteAsync(int id)
        {
            using var connection = _dbFactory.CreateConnection();
            await connection.OpenAsync();

            var sql = "UPDATE [dbo].[Пользователь] SET [IsDeleted] = 1 WHERE [Код] = @Id";

            using var command = new SqlCommand(sql, connection);
            command.Parameters.AddWithValue("@Id", id);

            var rowsAffected = await command.ExecuteNonQueryAsync();
            return rowsAffected > 0;
        }

        public async Task<string?> GetUserRoleAsync(int userId)
        {
            using var connection = _dbFactory.CreateConnection();
            await connection.OpenAsync();

            var sql = "SELECT [РольПользователя] FROM [dbo].[Пользователь] WHERE [Код] = @Id AND [IsDeleted] = 0";

            using var command = new SqlCommand(sql, connection);
            command.Parameters.AddWithValue("@Id", userId);

            var result = await command.ExecuteScalarAsync();
            return result != null ? result.ToString() : null;
        }

        private static User MapUser(IDataReader reader)
        {
            return new User
            {
                Id = reader.GetInt32(0),
                RoleName = reader.GetString(1),
                Name = reader.GetString(2),
                Email = reader.GetString(3),
                PasswordHash = reader.GetString(4),
                CreatedAt = reader.GetDateTime(5),
                IsDeleted = reader.GetBoolean(6)
            };
        }
    }
}
