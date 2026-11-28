using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Infrastructure;
using Microsoft.EntityFrameworkCore.Storage;
using Microsoft.Extensions.Logging;

namespace beeproperties.admin.webapi.repository.Context
{
    public interface IDatabaseSeeder
    {
        Task InitializeAsync(CancellationToken cancellationToken = default);
    }

    public class DatabaseSeeder : IDatabaseSeeder
    {
        private readonly BeePropertiesDbContext _dbContext;
        private readonly ILogger<DatabaseSeeder> _logger;

        public DatabaseSeeder(
            BeePropertiesDbContext dbContext,
            ILogger<DatabaseSeeder> logger)
        {
            _dbContext = dbContext;
            _logger = logger;
        }

        public async Task InitializeAsync(CancellationToken cancellationToken = default)
        {
            _logger.LogInformation("Connecting to SQL Server database (DefaultConnection) via Entity Framework Core...");

            // Ensure the database itself exists
            var creator = _dbContext.GetService<IRelationalDatabaseCreator>();
            if (!await creator.ExistsAsync(cancellationToken))
            {
                await creator.CreateAsync(cancellationToken);
            }

            // Ensure all 7 modular schemas and 27 tables exist even if the target database already contains unrelated tables
            var authUsersExists = await TableExistsAsync("Auth", "Users", cancellationToken);
            if (!authUsersExists)
            {
                _logger.LogInformation("Creating BeeProperties modular schemas and tables in target database...");
                await creator.CreateTablesAsync(cancellationToken);
                _logger.LogInformation("All 7 modular schemas and 27 tables created successfully.");
            }
            else
            {
                _logger.LogInformation("BeeProperties schemas and tables verified in target database.");
            }

            // Seed default Super Admin user if Auth.Users is empty
            if (!await _dbContext.Users.AnyAsync(cancellationToken))
            {
                _logger.LogInformation("Seeding default Administrator user in Auth.Users...");
                _dbContext.Users.Add(new UserDbEntity
                {
                    Username = "admin",
                    Email = "admin@beeproperties.com",
                    PasswordHash = "240be518fabd2724ddb6f04eeb1da5967448d7e831c08c8fa822809f74c720a9", // SHA-256 of "admin123"
                    Salt = "default_salt",
                    FullName = "Sarah Jenkins",
                    Role = "Super Admin",
                    Initials = "SJ",
                    Phone = "+91 98765 43210",
                    Title = "Super Admin",
                    IsActive = true,
                    CreatedAt = DateTime.UtcNow
                });
                await _dbContext.SaveChangesAsync(cancellationToken);
            }
        }

        private async Task<bool> TableExistsAsync(string schema, string table, CancellationToken cancellationToken)
        {
            var conn = _dbContext.Database.GetDbConnection();
            var shouldClose = conn.State != System.Data.ConnectionState.Open;
            if (shouldClose)
            {
                await conn.OpenAsync(cancellationToken);
            }

            try
            {
                using var cmd = conn.CreateCommand();
                cmd.CommandText = $"SELECT CASE WHEN OBJECT_ID(N'[{schema}].[{table}]', N'U') IS NOT NULL THEN 1 ELSE 0 END";
                var result = await cmd.ExecuteScalarAsync(cancellationToken);
                return Convert.ToInt32(result) == 1;
            }
            finally
            {
                if (shouldClose)
                {
                    await conn.CloseAsync();
                }
            }
        }
    }
}
