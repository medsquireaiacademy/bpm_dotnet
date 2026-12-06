using System.Data;
using Microsoft.Data.SqlClient;
using Microsoft.Extensions.Configuration;

namespace beeproperties.admin.webapi.repository.Context
{
    public interface ISqlConnectionFactory
    {
        IDbConnection CreateConnection();
        Task<SqlConnection> CreateOpenConnectionAsync(CancellationToken cancellationToken = default);
    }

    public class SqlConnectionFactory : ISqlConnectionFactory
    {
        private readonly string _connectionString;

        public SqlConnectionFactory(IConfiguration configuration)
        {
            _connectionString = configuration.GetConnectionString("DefaultConnection")
                ?? "Server=13.204.39.91;Database=BPM;User Id=sa;Password=dev1@dms;TrustServerCertificate=True;MultipleActiveResultSets=true;";
        }

        public IDbConnection CreateConnection()
        {
            return new SqlConnection(_connectionString);
        }

        public async Task<SqlConnection> CreateOpenConnectionAsync(CancellationToken cancellationToken = default)
        {
            var conn = new SqlConnection(_connectionString);
            await conn.OpenAsync(cancellationToken);
            return conn;
        }
    }
}
