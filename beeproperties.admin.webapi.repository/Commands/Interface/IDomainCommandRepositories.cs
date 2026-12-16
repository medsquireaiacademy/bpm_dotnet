using beeproperties.admin.webapi.models.DTO.Response;
using beeproperties.admin.webapi.repository.Entities;

namespace beeproperties.admin.webapi.repository.Commands.Interface
{
    public interface IPropertyCommandRepository
    {
        Task<PropertyEntity> AddPropertyAsync(PropertyEntity property, CancellationToken cancellationToken = default);
        Task<PropertyEntity?> UpdatePropertyAsync(PropertyEntity property, CancellationToken cancellationToken = default);
        Task<bool> DeletePropertyAsync(string id, CancellationToken cancellationToken = default);
        Task<RwaCommitteeMemberDto?> UpdateRwaCommitteeMemberAsync(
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
            CancellationToken cancellationToken = default);
    }

    public interface IMaintenanceCommandRepository
    {
        Task<MaintenanceRequestEntity> AddRequestAsync(MaintenanceRequestEntity request, CancellationToken cancellationToken = default);
        Task<MaintenanceRequestEntity?> UpdateRequestAsync(MaintenanceRequestEntity request, CancellationToken cancellationToken = default);
        Task<bool> DeleteRequestAsync(string id, CancellationToken cancellationToken = default);
    }

    public interface ISecurityCommandRepository
    {
        Task<SecurityDeploymentEntity> AddDeploymentAsync(SecurityDeploymentEntity deployment, CancellationToken cancellationToken = default);
        Task<SecurityDeploymentEntity?> UpdateDeploymentAsync(SecurityDeploymentEntity deployment, CancellationToken cancellationToken = default);
        Task<bool> DeleteDeploymentAsync(string id, CancellationToken cancellationToken = default);
    }

    public interface ISettingsCommandRepository
    {
        Task<ServiceCategoryEntity> AddCategoryAsync(ServiceCategoryEntity category, CancellationToken cancellationToken = default);
        Task<ServiceCategoryEntity?> UpdateCategoryAsync(ServiceCategoryEntity category, CancellationToken cancellationToken = default);
        Task<bool> DeleteCategoryAsync(string id, CancellationToken cancellationToken = default);
        Task SetLookupValuesAsync(string group, List<string> values, CancellationToken cancellationToken = default);
        Task<AppPreferencesEntity> UpdatePreferencesAsync(AppPreferencesEntity preferences, CancellationToken cancellationToken = default);
        Task ResetDataAsync(CancellationToken cancellationToken = default);
    }

    public interface IAuthCommandRepository
    {
        Task<AdminUserEntity> UpdateUserAsync(AdminUserEntity user, CancellationToken cancellationToken = default);
        Task<AdminUserEntity?> EnsurePortalUserAsync(
            string? email,
            string? phone,
            string passwordHash,
            string fullName,
            string role,
            string? title = null,
            bool isActive = true,
            CancellationToken cancellationToken = default);
        Task AddActivityAsync(ActivityEntity activity, CancellationToken cancellationToken = default);
        Task SaveUserTokenAsync(string userIdOrKey, string refreshToken, DateTime expiresAt, CancellationToken cancellationToken = default);
    }
}
