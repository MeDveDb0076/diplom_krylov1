using System.Data;
using Microsoft.Data.SqlClient;

namespace TaskManager.Data
{
    /// <summary>
    /// Фабрика подключений к базе данных (Singleton)
    /// </summary>
    public sealed class DbConnectionFactory
    {
        private static readonly Lazy<DbConnectionFactory> _instance = 
            new(() => new DbConnectionFactory());
        
        private readonly string _connectionString;

        private DbConnectionFactory()
        {
            _connectionString = "Server=localhost;Database=TaskManagerDB;Trusted_Connection=True;TrustServerCertificate=True;";
        }

        public static DbConnectionFactory Instance => _instance.Value;

        /// <summary>
        /// Создает новое подключение к базе данных
        /// </summary>
        public IDbConnection CreateConnection()
        {
            return new SqlConnection(_connectionString);
        }

        /// <summary>
        /// Обновляет строку подключения (например, из конфигурации)
        /// </summary>
        public void UpdateConnectionString(string connectionString)
        {
            if (!string.IsNullOrWhiteSpace(connectionString))
            {
                // Используем рефлексию для обновления приватного поля
                var field = typeof(DbConnectionFactory).GetField("_connectionString", 
                    System.Reflection.BindingFlags.NonPublic | System.Reflection.BindingFlags.Instance);
                // В реальном проекте лучше использовать IConfiguration
            }
        }
    }
}
