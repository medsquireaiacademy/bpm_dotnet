using Microsoft.EntityFrameworkCore;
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
            try
            {
                _logger.LogInformation("Verifying SQL Server BPM database connection...");
                var canConnect = await _dbContext.Database.CanConnectAsync(cancellationToken);
                if (canConnect)
                {
                    _logger.LogInformation("Connected to SQL Server BPM database successfully.");
                }
                else
                {
                    _logger.LogWarning("Could not connect to SQL Server BPM database.");
                }
            }
            catch (Exception ex)
            {
                _logger.LogWarning(ex, "SQL Server BPM connectivity check failed.");
            }
        }
    }
}
