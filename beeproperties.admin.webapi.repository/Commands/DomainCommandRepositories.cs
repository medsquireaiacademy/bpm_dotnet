using System.Data;
using System.Text.Json;
using beeproperties.admin.webapi.models.DTO.Response;
using beeproperties.admin.webapi.repository.Commands.Interface;
using beeproperties.admin.webapi.repository.Context;
using beeproperties.admin.webapi.repository.Entities;
using beeproperties.admin.webapi.repository.Helpers;
using beeproperties.admin.webapi.repository.Query;
using Dapper;

namespace beeproperties.admin.webapi.repository.Commands
{
    public class PropertyCommandRepository : IPropertyCommandRepository
    {
        private readonly ISqlConnectionFactory _connectionFactory;

        public PropertyCommandRepository(ISqlConnectionFactory connectionFactory)
        {
            _connectionFactory = connectionFactory;
        }

        public async Task<PropertyEntity> AddPropertyAsync(PropertyEntity property, CancellationToken cancellationToken = default)
        {
            return await SaveInternalAsync(null, property, cancellationToken) ?? property;
        }

        public async Task<PropertyEntity?> UpdatePropertyAsync(PropertyEntity property, CancellationToken cancellationToken = default)
        {
            if (string.IsNullOrWhiteSpace(property.Id)) return null;
            return await SaveInternalAsync(property.Id, property, cancellationToken);
        }

        public async Task<bool> DeletePropertyAsync(string id, CancellationToken cancellationToken = default)
        {
            if (string.IsNullOrWhiteSpace(id)) return false;
            await using var conn = await _connectionFactory.CreateOpenConnectionAsync(cancellationToken);
            var affected = await conn.ExecuteScalarAsync<int>(
                new CommandDefinition("[Property].[usp_DeleteProperty]", new { IdOrKey = id }, commandType: CommandType.StoredProcedure, cancellationToken: cancellationToken));
            return affected > 0;
        }

        public async Task<RwaCommitteeMemberDto?> UpdateRwaCommitteeMemberAsync(
            string propertyId,
            string memberId,
            string name,
            string role,
            string? flat,
            string? phone,
            string? email,
            string? imageUrl,
            string? blockId = null,
            string? blockName = null,
            CancellationToken cancellationToken = default)
        {
            if (string.IsNullOrWhiteSpace(propertyId) || string.IsNullOrWhiteSpace(memberId)) return null;
            await using var conn = await _connectionFactory.CreateOpenConnectionAsync(cancellationToken);
            return await conn.QueryFirstOrDefaultAsync<RwaCommitteeMemberDto>(
                new CommandDefinition(
                    "[Property].[usp_UpdateRwaCommitteeMember]",
                    new
                    {
                        PropertyIdOrKey = propertyId,
                        MemberIdOrKey = memberId,
                        Name = name,
                        Role = role,
                        Flat = flat,
                        Phone = phone,
                        Email = email,
                        ImageUrl = imageUrl,
                        BlockId = blockId,
                        BlockName = blockName
                    },
                    commandType: CommandType.StoredProcedure,
                    cancellationToken: cancellationToken));
        }

        private async Task<PropertyEntity?> SaveInternalAsync(string? idOrKey, PropertyEntity property, CancellationToken cancellationToken)
        {
            await using var conn = await _connectionFactory.CreateOpenConnectionAsync(cancellationToken);
            var savedId = await conn.ExecuteScalarAsync<string>(
                new CommandDefinition(
                    "[Property].[usp_SavePropertyGraph]",
                    new
                    {
                        IdOrKey = idOrKey,
                        property.Code,
                        property.Name,
                        property.Tagline,
                        property.PropertyType,
                        PropertyStatus = property.Status,
                        property.RegistrationNumber,
                        property.BuiltYear,
                        property.LandArea,
                        property.LandAreaValue,
                        property.LandAreaUnit,
                        property.HasMultipleApartments,
                        property.Description,
                        PrimaryImage = property.Image,
                        AdditionalImages = RepositorySqlHelper.SerializeOrNull(property.AdditionalImages),
                        ClearImages = true,
                        AddressLine1 = property.Address,
                        AddressLine2 = property.Address2,
                        property.City,
                        property.State,
                        PinCode = property.Zip,
                        property.Country,
                        property.MapLink,
                        property.Latitude,
                        property.Longitude,
                        property.PropertyManager,
                        property.PropertyManagerContact,
                        property.EmergencyContact,
                        property.InternalNotes,
                        Rating = (decimal)property.Rating,
                        property.AccentColor,
                        property.BadgeColor,
                        property.ArchitecturalStyle,
                        Features = RepositorySqlHelper.SerializeOrNull(property.Features),
                        ApartmentsJson = RepositorySqlHelper.SerializeOrNull(property.Apartments),
                        BlocksJson = RepositorySqlHelper.SerializeOrNull(property.Blocks),
                        DocumentsJson = RepositorySqlHelper.SerializeOrNull(property.Documents),
                        RwaJson = RepositorySqlHelper.SerializeOrNull(property.Rwa),
                        ParkingLevelsJson = RepositorySqlHelper.SerializeOrNull(property.ParkingLevels),
                        LiftsJson = RepositorySqlHelper.SerializeOrNull(property.Lifts),
                        CommonAreasJson = RepositorySqlHelper.SerializeOrNull(property.CommonAreas)
                    },
                    commandType: CommandType.StoredProcedure,
                    cancellationToken: cancellationToken));

            return string.IsNullOrWhiteSpace(savedId)
                ? null
                : await RepositorySqlHelper.LoadPropertyByIdAsync(conn, savedId, cancellationToken);
        }
    }

    public class MaintenanceCommandRepository : IMaintenanceCommandRepository
    {
        private readonly ISqlConnectionFactory _connectionFactory;

        public MaintenanceCommandRepository(ISqlConnectionFactory connectionFactory)
        {
            _connectionFactory = connectionFactory;
        }

        public async Task<MaintenanceRequestEntity> AddRequestAsync(MaintenanceRequestEntity request, CancellationToken cancellationToken = default)
        {
            return await SaveInternalAsync(null, request, cancellationToken) ?? request;
        }

        public async Task<MaintenanceRequestEntity?> UpdateRequestAsync(MaintenanceRequestEntity request, CancellationToken cancellationToken = default)
        {
            if (string.IsNullOrWhiteSpace(request.Id)) return null;
            return await SaveInternalAsync(request.Id, request, cancellationToken);
        }

        public async Task<bool> DeleteRequestAsync(string id, CancellationToken cancellationToken = default)
        {
            if (string.IsNullOrWhiteSpace(id)) return false;
            await using var conn = await _connectionFactory.CreateOpenConnectionAsync(cancellationToken);
            var affected = await conn.ExecuteScalarAsync<int>(
                new CommandDefinition("[Maintenance].[usp_DeleteRequest]", new { IdOrKey = id }, commandType: CommandType.StoredProcedure, cancellationToken: cancellationToken));
            return affected > 0;
        }

        private async Task<MaintenanceRequestEntity?> SaveInternalAsync(string? idOrKey, MaintenanceRequestEntity request, CancellationToken cancellationToken)
        {
            await using var conn = await _connectionFactory.CreateOpenConnectionAsync(cancellationToken);
            var savedId = await conn.ExecuteScalarAsync<string>(
                new CommandDefinition(
                    "[Maintenance].[usp_SaveRequest]",
                    new
                    {
                        IdOrKey = idOrKey,
                        request.TicketNumber,
                        PropertyIdOrKey = request.PropertyId,
                        BlockIdOrKey = request.BlockId,
                        FloorIdOrKey = request.FloorId,
                        request.FlatNumber,
                        request.LocationDescription,
                        request.Title,
                        request.Description,
                        request.Category,
                        request.Priority,
                        request.Status,
                        AssignedAgencyIdOrKey = request.AssignedAgencyId,
                        request.ReportedDate,
                        request.ScheduledDate,
                        ScheduledTimeSlot = request.ScheduledTime,
                        request.ResolutionNotes,
                        request.CompletedDate,
                        request.ReportedBy,
                        AttachmentsJson = RepositorySqlHelper.SerializeOrNull(request.Attachments),
                        PersonnelJson = RepositorySqlHelper.SerializeOrNull(request.AssignedPersonnel),
                        FeedbackJson = RepositorySqlHelper.SerializeOrNull(request.AdminFeedback)
                    },
                    commandType: CommandType.StoredProcedure,
                    cancellationToken: cancellationToken));

            return string.IsNullOrWhiteSpace(savedId)
                ? null
                : await RepositorySqlHelper.LoadMaintenanceByIdAsync(conn, savedId, cancellationToken);
        }
    }

    public class SecurityCommandRepository : ISecurityCommandRepository
    {
        private readonly ISqlConnectionFactory _connectionFactory;

        public SecurityCommandRepository(ISqlConnectionFactory connectionFactory)
        {
            _connectionFactory = connectionFactory;
        }

        public async Task<SecurityDeploymentEntity> AddDeploymentAsync(SecurityDeploymentEntity deployment, CancellationToken cancellationToken = default)
        {
            return await SaveInternalAsync(null, deployment, cancellationToken) ?? deployment;
        }

        public async Task<SecurityDeploymentEntity?> UpdateDeploymentAsync(SecurityDeploymentEntity deployment, CancellationToken cancellationToken = default)
        {
            if (string.IsNullOrWhiteSpace(deployment.Id)) return null;
            return await SaveInternalAsync(deployment.Id, deployment, cancellationToken);
        }

        public async Task<bool> DeleteDeploymentAsync(string id, CancellationToken cancellationToken = default)
        {
            if (string.IsNullOrWhiteSpace(id)) return false;
            await using var conn = await _connectionFactory.CreateOpenConnectionAsync(cancellationToken);
            var affected = await conn.ExecuteScalarAsync<int>(
                new CommandDefinition("[SecurityOps].[usp_DeleteDeployment]", new { IdOrKey = id }, commandType: CommandType.StoredProcedure, cancellationToken: cancellationToken));
            return affected > 0;
        }

        private async Task<SecurityDeploymentEntity?> SaveInternalAsync(string? idOrKey, SecurityDeploymentEntity deployment, CancellationToken cancellationToken)
        {
            await using var conn = await _connectionFactory.CreateOpenConnectionAsync(cancellationToken);
            var savedId = await conn.ExecuteScalarAsync<string>(
                new CommandDefinition(
                    "[SecurityOps].[usp_SaveDeployment]",
                    new
                    {
                        IdOrKey = idOrKey,
                        PropertyIdOrKey = deployment.PropertyId,
                        AgencyIdOrKey = deployment.AgencyId,
                        ZoneName = deployment.BlockName,
                        deployment.Shift,
                        deployment.RequiredGuards,
                        deployment.AllocatedGuards,
                        deployment.StartDate,
                        deployment.EndDate,
                        deployment.Status,
                        PersonnelJson = RepositorySqlHelper.SerializeOrNull(deployment.PersonnelNames)
                    },
                    commandType: CommandType.StoredProcedure,
                    cancellationToken: cancellationToken));

            return string.IsNullOrWhiteSpace(savedId)
                ? null
                : await RepositorySqlHelper.LoadSecurityByIdAsync(conn, savedId, cancellationToken);
        }
    }

    public class SettingsCommandRepository : ISettingsCommandRepository
    {
        private readonly ISqlConnectionFactory _connectionFactory;

        public SettingsCommandRepository(ISqlConnectionFactory connectionFactory)
        {
            _connectionFactory = connectionFactory;
        }

        public async Task<ServiceCategoryEntity> AddCategoryAsync(ServiceCategoryEntity category, CancellationToken cancellationToken = default)
        {
            await using var conn = await _connectionFactory.CreateOpenConnectionAsync(cancellationToken);
            return await conn.QuerySingleAsync<ServiceCategoryEntity>(
                new CommandDefinition(
                    "[Config].[usp_SaveServiceCategory]",
                    new { IdOrKey = (string?)null, category.Name, category.Description, category.Status },
                    commandType: CommandType.StoredProcedure,
                    cancellationToken: cancellationToken));
        }

        public async Task<ServiceCategoryEntity?> UpdateCategoryAsync(ServiceCategoryEntity category, CancellationToken cancellationToken = default)
        {
            if (string.IsNullOrWhiteSpace(category.Id)) return null;
            await using var conn = await _connectionFactory.CreateOpenConnectionAsync(cancellationToken);
            return await conn.QueryFirstOrDefaultAsync<ServiceCategoryEntity>(
                new CommandDefinition(
                    "[Config].[usp_SaveServiceCategory]",
                    new { IdOrKey = category.Id, category.Name, category.Description, category.Status },
                    commandType: CommandType.StoredProcedure,
                    cancellationToken: cancellationToken));
        }

        public async Task<bool> DeleteCategoryAsync(string id, CancellationToken cancellationToken = default)
        {
            if (string.IsNullOrWhiteSpace(id)) return false;
            await using var conn = await _connectionFactory.CreateOpenConnectionAsync(cancellationToken);
            var affected = await conn.ExecuteScalarAsync<int>(
                new CommandDefinition("[Config].[usp_DeleteServiceCategory]", new { IdOrKey = id }, commandType: CommandType.StoredProcedure, cancellationToken: cancellationToken));
            return affected > 0;
        }

        public async Task SetLookupValuesAsync(string group, List<string> values, CancellationToken cancellationToken = default)
        {
            await using var conn = await _connectionFactory.CreateOpenConnectionAsync(cancellationToken);
            await conn.ExecuteAsync(
                new CommandDefinition(
                    "[Config].[usp_SetLookups]",
                    new { LookupGroup = group, ValuesJson = JsonSerializer.Serialize(values) },
                    commandType: CommandType.StoredProcedure,
                    cancellationToken: cancellationToken));
        }

        public async Task<AppPreferencesEntity> UpdatePreferencesAsync(AppPreferencesEntity preferences, CancellationToken cancellationToken = default)
        {
            var prefsJson = !string.IsNullOrWhiteSpace(preferences.PreferencesJson)
                ? preferences.PreferencesJson
                : JsonSerializer.Serialize(new
                {
                    emailNotifications = preferences.EmailNotifications,
                    autoAssignCompatibleAgency = preferences.AutoAssignCompatibleAgency,
                    defaultScheduledSlot = preferences.DefaultScheduledSlot
                });

            int? adminUserId = int.TryParse(preferences.AdminUserId, out var parsed) ? parsed : null;
            await using var conn = await _connectionFactory.CreateOpenConnectionAsync(cancellationToken);
            var saved = await conn.QuerySingleAsync<AppPreferencesEntity>(
                new CommandDefinition(
                    "[Config].[usp_SavePreferences]",
                    new { AdminUserId = adminUserId, preferences.Theme, PreferencesJson = prefsJson },
                    commandType: CommandType.StoredProcedure,
                    cancellationToken: cancellationToken));

            return SettingsQueryRepository.HydratePreferences(saved);
        }

        public async Task ResetDataAsync(CancellationToken cancellationToken = default)
        {
            // Reset application preferences to default values without deleting operational SQL Server records
            await UpdatePreferencesAsync(new AppPreferencesEntity(), cancellationToken);
        }
    }

    public class AuthCommandRepository : IAuthCommandRepository
    {
        private readonly ISqlConnectionFactory _connectionFactory;

        public AuthCommandRepository(ISqlConnectionFactory connectionFactory)
        {
            _connectionFactory = connectionFactory;
        }

        public async Task<AdminUserEntity> UpdateUserAsync(AdminUserEntity user, CancellationToken cancellationToken = default)
        {
            await using var conn = await _connectionFactory.CreateOpenConnectionAsync(cancellationToken);
            var key = !string.IsNullOrWhiteSpace(user.Id) ? user.Id : user.Username;
            var updated = await conn.QueryFirstOrDefaultAsync<AdminUserEntity>(
                new CommandDefinition(
                    "[Auth].[usp_UpdateUser]",
                    new
                    {
                        IdOrKey = key,
                        user.FullName,
                        user.Email,
                        user.Phone,
                        user.Title,
                        user.PasswordHash,
                        user.LastLoginAt
                    },
                    commandType: CommandType.StoredProcedure,
                    cancellationToken: cancellationToken));

            return AuthQueryRepository.HydrateUser(updated) ?? user;
        }

        public async Task<AdminUserEntity?> EnsurePortalUserAsync(
            string? email,
            string? phone,
            string passwordHash,
            string fullName,
            string role,
            string? title = null,
            bool isActive = true,
            CancellationToken cancellationToken = default)
        {
            if (string.IsNullOrWhiteSpace(email) && string.IsNullOrWhiteSpace(phone))
            {
                return null;
            }

            await using var conn = await _connectionFactory.CreateOpenConnectionAsync(cancellationToken);
            var ensured = await conn.QueryFirstOrDefaultAsync<AdminUserEntity>(
                new CommandDefinition(
                    "[Auth].[usp_EnsurePortalUser]",
                    new
                    {
                        Email = email,
                        Phone = phone,
                        PasswordHash = passwordHash,
                        Salt = "default_salt",
                        FullName = fullName,
                        Role = role,
                        Title = title,
                        IsActive = isActive
                    },
                    commandType: CommandType.StoredProcedure,
                    cancellationToken: cancellationToken));

            return AuthQueryRepository.HydrateUser(ensured);
        }

        public async Task AddActivityAsync(ActivityEntity activity, CancellationToken cancellationToken = default)
        {
            await using var conn = await _connectionFactory.CreateOpenConnectionAsync(cancellationToken);
            var id = await conn.ExecuteScalarAsync<string>(
                new CommandDefinition(
                    "[Auth].[usp_AddActivity]",
                    new
                    {
                        activity.ActivityType,
                        activity.Title,
                        activity.Description,
                        activity.Icon,
                        activity.EntityId
                    },
                    commandType: CommandType.StoredProcedure,
                    cancellationToken: cancellationToken));

            if (!string.IsNullOrWhiteSpace(id))
            {
                activity.Id = id;
            }
        }

        public async Task SaveUserTokenAsync(string userIdOrKey, string refreshToken, DateTime expiresAt, CancellationToken cancellationToken = default)
        {
            await using var conn = await _connectionFactory.CreateOpenConnectionAsync(cancellationToken);
            await conn.ExecuteAsync(
                new CommandDefinition(
                    "[Auth].[usp_SaveUserToken]",
                    new { UserIdOrKey = userIdOrKey, RefreshToken = refreshToken, ExpiresAt = expiresAt },
                    commandType: CommandType.StoredProcedure,
                    cancellationToken: cancellationToken));
        }
    }
}
