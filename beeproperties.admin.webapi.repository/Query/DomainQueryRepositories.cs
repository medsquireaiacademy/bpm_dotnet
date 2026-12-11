using System.Data;
using System.Text.Json;
using beeproperties.admin.webapi.repository.Context;
using beeproperties.admin.webapi.repository.Entities;
using beeproperties.admin.webapi.repository.Helpers;
using beeproperties.admin.webapi.repository.Query.Interface;
using Dapper;

namespace beeproperties.admin.webapi.repository.Query
{
    public class PropertyQueryRepository : IPropertyQueryRepository
    {
        private readonly ISqlConnectionFactory _connectionFactory;

        public PropertyQueryRepository(ISqlConnectionFactory connectionFactory)
        {
            _connectionFactory = connectionFactory;
        }

        public async Task<List<PropertyEntity>> GetAllAsync(CancellationToken cancellationToken = default)
        {
            await using var conn = await _connectionFactory.CreateOpenConnectionAsync(cancellationToken);
            using var multi = await conn.QueryMultipleAsync(
                new CommandDefinition("[Property].[usp_GetAllProperties]", commandType: CommandType.StoredProcedure, cancellationToken: cancellationToken));
            return await RepositorySqlHelper.ReadPropertiesAsync(multi);
        }

        public async Task<PropertyEntity?> GetByIdAsync(string id, CancellationToken cancellationToken = default)
        {
            if (string.IsNullOrWhiteSpace(id)) return null;
            await using var conn = await _connectionFactory.CreateOpenConnectionAsync(cancellationToken);
            return await RepositorySqlHelper.LoadPropertyByIdAsync(conn, id, cancellationToken);
        }

        public async Task<bool> ExistsAsync(string id, CancellationToken cancellationToken = default)
        {
            return await GetByIdAsync(id, cancellationToken) != null;
        }
    }

    public class MaintenanceQueryRepository : IMaintenanceQueryRepository
    {
        private readonly ISqlConnectionFactory _connectionFactory;

        public MaintenanceQueryRepository(ISqlConnectionFactory connectionFactory)
        {
            _connectionFactory = connectionFactory;
        }

        public async Task<List<MaintenanceRequestEntity>> GetAllAsync(CancellationToken cancellationToken = default)
        {
            await using var conn = await _connectionFactory.CreateOpenConnectionAsync(cancellationToken);
            using var multi = await conn.QueryMultipleAsync(
                new CommandDefinition("[Maintenance].[usp_GetRequests]", new { PropertyIdOrKey = (string?)null, AgencyIdOrKey = (string?)null }, commandType: CommandType.StoredProcedure, cancellationToken: cancellationToken));
            return await RepositorySqlHelper.ReadMaintenanceRequestsAsync(multi);
        }

        public async Task<MaintenanceRequestEntity?> GetByIdAsync(string id, CancellationToken cancellationToken = default)
        {
            if (string.IsNullOrWhiteSpace(id)) return null;
            await using var conn = await _connectionFactory.CreateOpenConnectionAsync(cancellationToken);
            return await RepositorySqlHelper.LoadMaintenanceByIdAsync(conn, id, cancellationToken);
        }

        public async Task<List<MaintenanceRequestEntity>> GetByPropertyIdAsync(string propertyId, CancellationToken cancellationToken = default)
        {
            await using var conn = await _connectionFactory.CreateOpenConnectionAsync(cancellationToken);
            using var multi = await conn.QueryMultipleAsync(
                new CommandDefinition("[Maintenance].[usp_GetRequests]", new { PropertyIdOrKey = propertyId, AgencyIdOrKey = (string?)null }, commandType: CommandType.StoredProcedure, cancellationToken: cancellationToken));
            return await RepositorySqlHelper.ReadMaintenanceRequestsAsync(multi);
        }

        public async Task<List<MaintenanceRequestEntity>> GetByAgencyIdAsync(string agencyId, CancellationToken cancellationToken = default)
        {
            await using var conn = await _connectionFactory.CreateOpenConnectionAsync(cancellationToken);
            using var multi = await conn.QueryMultipleAsync(
                new CommandDefinition("[Maintenance].[usp_GetRequests]", new { PropertyIdOrKey = (string?)null, AgencyIdOrKey = agencyId }, commandType: CommandType.StoredProcedure, cancellationToken: cancellationToken));
            return await RepositorySqlHelper.ReadMaintenanceRequestsAsync(multi);
        }
    }

    public class SecurityQueryRepository : ISecurityQueryRepository
    {
        private readonly ISqlConnectionFactory _connectionFactory;

        public SecurityQueryRepository(ISqlConnectionFactory connectionFactory)
        {
            _connectionFactory = connectionFactory;
        }

        public async Task<List<SecurityDeploymentEntity>> GetAllAsync(CancellationToken cancellationToken = default)
        {
            await using var conn = await _connectionFactory.CreateOpenConnectionAsync(cancellationToken);
            using var multi = await conn.QueryMultipleAsync(
                new CommandDefinition("[SecurityOps].[usp_GetDeployments]", new { PropertyIdOrKey = (string?)null }, commandType: CommandType.StoredProcedure, cancellationToken: cancellationToken));
            return await RepositorySqlHelper.ReadSecurityDeploymentsAsync(multi);
        }

        public async Task<SecurityDeploymentEntity?> GetByIdAsync(string id, CancellationToken cancellationToken = default)
        {
            if (string.IsNullOrWhiteSpace(id)) return null;
            await using var conn = await _connectionFactory.CreateOpenConnectionAsync(cancellationToken);
            return await RepositorySqlHelper.LoadSecurityByIdAsync(conn, id, cancellationToken);
        }

        public async Task<List<SecurityDeploymentEntity>> GetByPropertyIdAsync(string propertyId, CancellationToken cancellationToken = default)
        {
            await using var conn = await _connectionFactory.CreateOpenConnectionAsync(cancellationToken);
            using var multi = await conn.QueryMultipleAsync(
                new CommandDefinition("[SecurityOps].[usp_GetDeployments]", new { PropertyIdOrKey = propertyId }, commandType: CommandType.StoredProcedure, cancellationToken: cancellationToken));
            return await RepositorySqlHelper.ReadSecurityDeploymentsAsync(multi);
        }
    }

    public class SettingsQueryRepository : ISettingsQueryRepository
    {
        private readonly ISqlConnectionFactory _connectionFactory;

        public SettingsQueryRepository(ISqlConnectionFactory connectionFactory)
        {
            _connectionFactory = connectionFactory;
        }

        public async Task<List<ServiceCategoryEntity>> GetServiceCategoriesAsync(CancellationToken cancellationToken = default)
        {
            await using var conn = await _connectionFactory.CreateOpenConnectionAsync(cancellationToken);
            var items = await conn.QueryAsync<ServiceCategoryEntity>(
                new CommandDefinition("[Config].[usp_GetServiceCategories]", commandType: CommandType.StoredProcedure, cancellationToken: cancellationToken));
            return items.ToList();
        }

        public async Task<ServiceCategoryEntity?> GetServiceCategoryByIdAsync(string id, CancellationToken cancellationToken = default)
        {
            if (string.IsNullOrWhiteSpace(id)) return null;
            await using var conn = await _connectionFactory.CreateOpenConnectionAsync(cancellationToken);
            return await conn.QueryFirstOrDefaultAsync<ServiceCategoryEntity>(
                new CommandDefinition("[Config].[usp_GetServiceCategoryById]", new { IdOrKey = id }, commandType: CommandType.StoredProcedure, cancellationToken: cancellationToken));
        }

        public async Task<List<IssueCategoryEntity>> GetIssueCategoriesAsync(CancellationToken cancellationToken = default)
        {
            await using var conn = await _connectionFactory.CreateOpenConnectionAsync(cancellationToken);
            var items = await conn.QueryAsync<IssueCategoryEntity>(
                new CommandDefinition("[Config].[usp_GetIssueCategories]", commandType: CommandType.StoredProcedure, cancellationToken: cancellationToken));
            return items.ToList();
        }

        public async Task<List<IssueSubCategoryEntity>> GetIssueSubCategoriesAsync(int? issueCategoryId = null, CancellationToken cancellationToken = default)
        {
            await using var conn = await _connectionFactory.CreateOpenConnectionAsync(cancellationToken);
            var items = await conn.QueryAsync<IssueSubCategoryEntity>(
                new CommandDefinition("[Config].[usp_GetIssueSubCategories]", new { IssueCategoryId = issueCategoryId }, commandType: CommandType.StoredProcedure, cancellationToken: cancellationToken));
            return items.ToList();
        }

        public async Task<List<string>> GetLookupsAsync(string group, CancellationToken cancellationToken = default)
        {
            await using var conn = await _connectionFactory.CreateOpenConnectionAsync(cancellationToken);
            var items = await conn.QueryAsync<string>(
                new CommandDefinition("[Config].[usp_GetLookups]", new { LookupGroup = group }, commandType: CommandType.StoredProcedure, cancellationToken: cancellationToken));
            return items.ToList();
        }

        public async Task<AppPreferencesEntity> GetPreferencesAsync(CancellationToken cancellationToken = default)
        {
            await using var conn = await _connectionFactory.CreateOpenConnectionAsync(cancellationToken);
            var row = await conn.QueryFirstOrDefaultAsync<AppPreferencesEntity>(
                new CommandDefinition("[Config].[usp_GetPreferences]", commandType: CommandType.StoredProcedure, cancellationToken: cancellationToken));
            return HydratePreferences(row ?? new AppPreferencesEntity());
        }

        internal static AppPreferencesEntity HydratePreferences(AppPreferencesEntity prefs)
        {
            if (!string.IsNullOrWhiteSpace(prefs.PreferencesJson))
            {
                try
                {
                    using var doc = JsonDocument.Parse(prefs.PreferencesJson);
                    var root = doc.RootElement;
                    if (root.TryGetProperty("emailNotifications", out var en) && (en.ValueKind == JsonValueKind.True || en.ValueKind == JsonValueKind.False))
                    {
                        prefs.EmailNotifications = en.GetBoolean();
                    }
                    if (root.TryGetProperty("autoAssignCompatibleAgency", out var aa) && (aa.ValueKind == JsonValueKind.True || aa.ValueKind == JsonValueKind.False))
                    {
                        prefs.AutoAssignCompatibleAgency = aa.GetBoolean();
                    }
                    if (root.TryGetProperty("defaultScheduledSlot", out var slot) && slot.ValueKind == JsonValueKind.String)
                    {
                        prefs.DefaultScheduledSlot = slot.GetString() ?? prefs.DefaultScheduledSlot;
                    }
                }
                catch
                {
                }
            }
            return prefs;
        }
    }

    public class AuthQueryRepository : IAuthQueryRepository
    {
        private readonly ISqlConnectionFactory _connectionFactory;

        public AuthQueryRepository(ISqlConnectionFactory connectionFactory)
        {
            _connectionFactory = connectionFactory;
        }

        public async Task<AdminUserEntity?> GetUserByEmailOrPhoneAsync(string identifier, CancellationToken cancellationToken = default)
        {
            if (string.IsNullOrWhiteSpace(identifier)) return null;
            await using var conn = await _connectionFactory.CreateOpenConnectionAsync(cancellationToken);
            var user = await conn.QueryFirstOrDefaultAsync<AdminUserEntity>(
                new CommandDefinition("[Auth].[usp_GetUser]", new { Key = identifier.Trim(), LoginOnly = true }, commandType: CommandType.StoredProcedure, cancellationToken: cancellationToken));
            return HydrateUser(user);
        }

        public async Task<AdminUserEntity?> GetUserByUsernameAsync(string username, CancellationToken cancellationToken = default)
        {
            if (string.IsNullOrWhiteSpace(username)) return null;
            await using var conn = await _connectionFactory.CreateOpenConnectionAsync(cancellationToken);
            var user = await conn.QueryFirstOrDefaultAsync<AdminUserEntity>(
                new CommandDefinition("[Auth].[usp_GetUser]", new { Key = username }, commandType: CommandType.StoredProcedure, cancellationToken: cancellationToken));
            return HydrateUser(user);
        }

        public async Task<AdminUserEntity?> GetUserByIdAsync(string id, CancellationToken cancellationToken = default)
        {
            if (string.IsNullOrWhiteSpace(id)) return null;
            await using var conn = await _connectionFactory.CreateOpenConnectionAsync(cancellationToken);
            var user = await conn.QueryFirstOrDefaultAsync<AdminUserEntity>(
                new CommandDefinition("[Auth].[usp_GetUser]", new { Key = id }, commandType: CommandType.StoredProcedure, cancellationToken: cancellationToken));
            return HydrateUser(user);
        }

        public async Task<List<ActivityEntity>> GetRecentActivitiesAsync(int limit = 10, string? type = null, CancellationToken cancellationToken = default)
        {
            await using var conn = await _connectionFactory.CreateOpenConnectionAsync(cancellationToken);
            var items = await conn.QueryAsync<ActivityEntity>(
                new CommandDefinition("[Auth].[usp_GetRecentActivities]", new { Limit = limit > 0 ? limit : 10, ActivityType = type }, commandType: CommandType.StoredProcedure, cancellationToken: cancellationToken));
            return items.ToList();
        }

        internal static AdminUserEntity? HydrateUser(AdminUserEntity? user)
        {
            if (user == null) return null;
            var parts = user.FullName.Split(' ', StringSplitOptions.RemoveEmptyEntries);
            user.Initials = parts.Length > 1
                ? $"{parts[0][0]}{parts[1][0]}".ToUpperInvariant()
                : user.FullName.Length >= 2 ? user.FullName[..2].ToUpperInvariant() : "SA";
            return user;
        }
    }
}
