using System.Data;
using beeproperties.admin.webapi.repository.Context;
using beeproperties.admin.webapi.repository.Entities;
using Dapper;

namespace beeproperties.admin.webapi.repository.Portal
{
    public class PortalAmenityBookingEntity
    {
        public string Id { get; set; } = string.Empty;
        public string AmenityId { get; set; } = string.Empty;
        public string AmenityName { get; set; } = string.Empty;
        public string AmenityCategory { get; set; } = string.Empty;
        public string? PropertyId { get; set; }
        public string? PropertyName { get; set; }
        public string? FlatNumber { get; set; }
        public string ResidentName { get; set; } = string.Empty;
        public string? ResidentPhone { get; set; }
        public string BookingDate { get; set; } = string.Empty;
        public string TimeSlot { get; set; } = string.Empty;
        public string Purpose { get; set; } = string.Empty;
        public string Status { get; set; } = "Pending";
        public DateTime CreatedAt { get; set; }
    }

    public class PortalAnnouncementEntity
    {
        public string Id { get; set; } = string.Empty;
        public string? CommunityId { get; set; }
        public string? PropertyId { get; set; }
        public string? PropertyName { get; set; }
        public string Title { get; set; } = string.Empty;
        public string Message { get; set; } = string.Empty;
        public string Category { get; set; } = "General";
        public string Priority { get; set; } = "Normal";
        public string TargetAudience { get; set; } = "All";
        public string PublishedBy { get; set; } = "Admin";
        public DateTime PublishedAt { get; set; }
        public DateTime? ScheduledAt { get; set; }
        public string Status { get; set; } = "Published";
        public DateTime? ExpiresAt { get; set; }
        public bool IsPinned { get; set; }
    }

    public class PortalNotificationEntity
    {
        public string Id { get; set; } = string.Empty;
        public string? UserId { get; set; }
        public string? PropertyId { get; set; }
        public string TargetPortal { get; set; } = "All";
        public string Title { get; set; } = string.Empty;
        public string Message { get; set; } = string.Empty;
        public string NotificationType { get; set; } = "info";
        public string? RelatedType { get; set; }
        public string? RelatedId { get; set; }
        public bool IsRead { get; set; }
        public DateTime CreatedAt { get; set; }
    }

    public class PortalResidentDto
    {
        public string Id { get; set; } = string.Empty;
        public string PropertyId { get; set; } = string.Empty;
        public string PropertyName { get; set; } = string.Empty;
        public string BlockCode { get; set; } = string.Empty;
        public string BlockName { get; set; } = string.Empty;
        public int FloorNumber { get; set; }
        public string FlatId { get; set; } = string.Empty;
        public string FlatNumber { get; set; } = string.Empty;
        public string ResidentType { get; set; } = string.Empty;
        public string FullName { get; set; } = string.Empty;
        public string Phone { get; set; } = string.Empty;
        public string? Email { get; set; }
        public string? LeaseStartDate { get; set; }
        public string? LeaseEndDate { get; set; }
        public string? VehicleNumber { get; set; }
        public string? ParkingSlot { get; set; }
        public string? PetDetails { get; set; }
        public string? EmergencyContactName { get; set; }
        public string? EmergencyContactPhone { get; set; }
        public string? TenancyId { get; set; }
        public bool IsActive { get; set; }
    }

    public class PortalFlatTenancyDto
    {
        public string Id { get; set; } = string.Empty;
        public string PropertyId { get; set; } = string.Empty;
        public string PropertyName { get; set; } = string.Empty;
        public string BlockCode { get; set; } = string.Empty;
        public string BlockName { get; set; } = string.Empty;
        public int FloorNumber { get; set; }
        public string FlatId { get; set; } = string.Empty;
        public string FlatNumber { get; set; } = string.Empty;
        public int? OwnerResidentId { get; set; }
        public string? OwnerUserId { get; set; }
        public string? OwnerName { get; set; }
        public string? OwnerPhone { get; set; }
        public string ActionType { get; set; } = "ADD_TENANT";
        public int? PreviousTenancyId { get; set; }
        public int? TenantResidentId { get; set; }
        public string TenantName { get; set; } = string.Empty;
        public string TenantPhone { get; set; } = string.Empty;
        public string? TenantEmail { get; set; }
        public string? LeaseStartDate { get; set; }
        public string? LeaseEndDate { get; set; }
        public string? Notes { get; set; }
        public string Status { get; set; } = "Pending";
        public bool IsCurrentOccupant { get; set; }
        public string? ReviewedBy { get; set; }
        public DateTime? ReviewedAt { get; set; }
        public string? ReviewNotes { get; set; }
        public DateTime CreatedAt { get; set; }
    }

    public class PortalVehicleEntity
    {
        public string Id { get; set; } = string.Empty;
        public string PropertyId { get; set; } = string.Empty;
        public string? FlatId { get; set; }
        public string? FlatNumber { get; set; }
        public string VehicleNumber { get; set; } = string.Empty;
        public string VehicleType { get; set; } = "Car";
        public string? MakeModel { get; set; }
        public string? Color { get; set; }
        public string? ParkingSlot { get; set; }
        public bool IsActive { get; set; }
    }

    public class PortalPetEntity
    {
        public string Id { get; set; } = string.Empty;
        public string PropertyId { get; set; } = string.Empty;
        public string? FlatId { get; set; }
        public string? FlatNumber { get; set; }
        public string PetName { get; set; } = string.Empty;
        public string Species { get; set; } = "Dog";
        public string? Breed { get; set; }
        public int AgeYears { get; set; }
        public string VaccinationStatus { get; set; } = "Up to date";
        public bool IsActive { get; set; }
    }

    public class PortalMaintenanceDueEntity
    {
        public string Id { get; set; } = string.Empty;
        public string PropertyId { get; set; } = string.Empty;
        public string PropertyName { get; set; } = string.Empty;
        public string FlatNumber { get; set; } = string.Empty;
        public string ResidentName { get; set; } = string.Empty;
        public string BillingMonth { get; set; } = string.Empty;
        public decimal Amount { get; set; }
        public string DueDate { get; set; } = string.Empty;
        public string Status { get; set; } = "Pending";
        public DateTime? PaidDate { get; set; }
        public string? PaymentMethod { get; set; }
        public string? TransactionRef { get; set; }
    }

    public class PortalRegistrationRequestEntity
    {
        public string Id { get; set; } = string.Empty;
        public string PropertyId { get; set; } = string.Empty;
        public string PropertyName { get; set; } = string.Empty;
        public string FlatNumber { get; set; } = string.Empty;
        public string FullName { get; set; } = string.Empty;
        public string ResidentType { get; set; } = "Tenant";
        public string Phone { get; set; } = string.Empty;
        public string? Email { get; set; }
        public string Status { get; set; } = "Pending";
        public string? Notes { get; set; }
        public DateTime SubmittedAt { get; set; }
        public string? ReviewedBy { get; set; }
        public DateTime? ReviewedAt { get; set; }
    }

    public class PortalGovernanceMemberEntity
    {
        public string Id { get; set; } = string.Empty;
        public string? AgencyId { get; set; }
        public string? PropertyId { get; set; }
        public string? PropertyName { get; set; }
        public string Level { get; set; } = string.Empty;
        public string? BlockCode { get; set; }
        public string Name { get; set; } = string.Empty;
        public string Role { get; set; } = string.Empty;
        public string? Email { get; set; }
        public string? Phone { get; set; }
        public string? Office { get; set; }
        public string? Shift { get; set; }
        public string? Scope { get; set; }
        public string Status { get; set; } = "Active";
    }

    public interface IPortalRepository
    {
        Task<List<CommunityAmenityEntity>> GetAmenitiesAsync(string? communityId, string? propertyId = null, CancellationToken ct = default);
        Task<List<PortalAmenityBookingEntity>> GetAmenityBookingsAsync(string? propertyId, CancellationToken ct = default);
        Task<PortalAmenityBookingEntity> SaveAmenityBookingAsync(string? id, PortalAmenityBookingEntity booking, CancellationToken ct = default);

        Task<List<PortalAnnouncementEntity>> GetAnnouncementsAsync(string? propertyId, bool includeUnpublished = false, CancellationToken ct = default);
        Task<PortalAnnouncementEntity> SaveAnnouncementAsync(PortalAnnouncementEntity announcement, CancellationToken ct = default);
        Task<PortalAnnouncementEntity?> PublishAnnouncementNowAsync(int id, CancellationToken ct = default);
        Task<int> PublishDueAnnouncementsAsync(CancellationToken ct = default);
        Task<bool> DeleteAnnouncementAsync(string id, CancellationToken ct = default);

        Task<List<PortalNotificationEntity>> GetNotificationsAsync(string? targetPortal, string? propertyId, int limit, CancellationToken ct = default);
        Task<PortalNotificationEntity> AddNotificationAsync(PortalNotificationEntity notification, CancellationToken ct = default);
        Task<bool> MarkNotificationReadAsync(string id, CancellationToken ct = default);

        Task<List<PortalResidentDto>> GetResidentsAsync(string? propertyId, string? flatId = null, CancellationToken ct = default);
        Task<PortalResidentDto> SaveResidentAsync(PortalResidentDto resident, CancellationToken ct = default);
        Task<bool> DeleteResidentAsync(string id, CancellationToken ct = default);

        Task<List<PortalFlatTenancyDto>> GetFlatTenanciesAsync(string? propertyId, string? flatId = null, string? status = null, CancellationToken ct = default);
        Task<PortalFlatTenancyDto?> RequestFlatTenancyAsync(PortalFlatTenancyDto request, CancellationToken ct = default);
        Task<bool> ReviewFlatTenancyAsync(string id, string status, string? reviewedBy, string? reviewNotes, CancellationToken ct = default);

        Task<List<PortalVehicleEntity>> GetVehiclesAsync(string? propertyId, string? flatNumber, CancellationToken ct = default);
        Task<PortalVehicleEntity> SaveVehicleAsync(PortalVehicleEntity vehicle, CancellationToken ct = default);
        Task<bool> DeleteVehicleAsync(string id, CancellationToken ct = default);

        Task<List<PortalPetEntity>> GetPetsAsync(string? propertyId, string? flatNumber, CancellationToken ct = default);
        Task<PortalPetEntity> SavePetAsync(PortalPetEntity pet, CancellationToken ct = default);
        Task<bool> DeletePetAsync(string id, CancellationToken ct = default);

        Task<List<PortalMaintenanceDueEntity>> GetMaintenanceDuesAsync(string? propertyId, CancellationToken ct = default);
        Task<bool> PayMaintenanceDueAsync(string id, string paymentMethod, string? transactionRef, CancellationToken ct = default);

        Task<List<PortalRegistrationRequestEntity>> GetRegistrationRequestsAsync(string? propertyId, CancellationToken ct = default);
        Task<PortalRegistrationRequestEntity> SaveRegistrationRequestAsync(PortalRegistrationRequestEntity req, CancellationToken ct = default);
        Task<bool> ReviewRegistrationRequestAsync(string id, string status, string? reviewedBy, string? notes, CancellationToken ct = default);

        Task<List<PortalGovernanceMemberEntity>> GetGovernanceMembersAsync(string? agencyId, CancellationToken ct = default);
        Task<PortalGovernanceMemberEntity> SaveGovernanceMemberAsync(PortalGovernanceMemberEntity member, CancellationToken ct = default);
        Task<bool> DeleteGovernanceMemberAsync(string id, CancellationToken ct = default);
        Task<List<PortalGovernanceMemberEntity>> GetAuthUsersAsync(CancellationToken ct = default);
    }

    public class PortalRepository : IPortalRepository
    {
        private readonly ISqlConnectionFactory _connectionFactory;

        public PortalRepository(ISqlConnectionFactory connectionFactory)
        {
            _connectionFactory = connectionFactory;
        }

        public async Task<List<CommunityAmenityEntity>> GetAmenitiesAsync(string? communityId, string? propertyId = null, CancellationToken ct = default)
        {
            await using var conn = await _connectionFactory.CreateOpenConnectionAsync(ct);
            var rows = await conn.QueryAsync<CommunityAmenityEntity>(
                new CommandDefinition("[Community].[usp_GetAmenities]", new { CommunityIdOrKey = communityId, PropertyIdOrKey = propertyId }, commandType: CommandType.StoredProcedure, cancellationToken: ct));
            return rows.ToList();
        }

        public async Task<List<PortalAmenityBookingEntity>> GetAmenityBookingsAsync(string? propertyId, CancellationToken ct = default)
        {
            await using var conn = await _connectionFactory.CreateOpenConnectionAsync(ct);
            var rows = await conn.QueryAsync<PortalAmenityBookingEntity>(
                new CommandDefinition("[Community].[usp_GetAmenityBookings]", new { PropertyIdOrKey = propertyId }, commandType: CommandType.StoredProcedure, cancellationToken: ct));
            return rows.ToList();
        }

        public async Task<PortalAmenityBookingEntity> SaveAmenityBookingAsync(string? id, PortalAmenityBookingEntity booking, CancellationToken ct = default)
        {
            await using var conn = await _connectionFactory.CreateOpenConnectionAsync(ct);
            return await conn.QuerySingleAsync<PortalAmenityBookingEntity>(
                new CommandDefinition("[Community].[usp_SaveAmenityBooking]", new
                {
                    IdOrKey = id,
                    AmenityIdOrKey = booking.AmenityId,
                    PropertyIdOrKey = booking.PropertyId,
                    booking.FlatNumber,
                    booking.ResidentName,
                    booking.ResidentPhone,
                    booking.BookingDate,
                    booking.TimeSlot,
                    booking.Purpose,
                    booking.Status
                }, commandType: CommandType.StoredProcedure, cancellationToken: ct));
        }

        public async Task<List<PortalAnnouncementEntity>> GetAnnouncementsAsync(string? propertyId, bool includeUnpublished = false, CancellationToken ct = default)
        {
            await using var conn = await _connectionFactory.CreateOpenConnectionAsync(ct);
            var rows = await conn.QueryAsync<PortalAnnouncementEntity>(
                new CommandDefinition("[Community].[usp_GetAnnouncements]", new
                {
                    PropertyIdOrKey = propertyId,
                    IncludeUnpublished = includeUnpublished
                }, commandType: CommandType.StoredProcedure, cancellationToken: ct));
            return rows.ToList();
        }

        public async Task<PortalAnnouncementEntity> SaveAnnouncementAsync(PortalAnnouncementEntity announcement, CancellationToken ct = default)
        {
            await using var conn = await _connectionFactory.CreateOpenConnectionAsync(ct);
            int? parsedId = int.TryParse(announcement.Id, out var numericId) && numericId > 0 ? numericId : null;
            DateTime? scheduledUtc = announcement.ScheduledAt.HasValue
                ? (announcement.ScheduledAt.Value.Kind == DateTimeKind.Unspecified
                    ? DateTime.SpecifyKind(announcement.ScheduledAt.Value, DateTimeKind.Utc)
                    : announcement.ScheduledAt.Value.ToUniversalTime())
                : null;

            return await conn.QuerySingleAsync<PortalAnnouncementEntity>(
                new CommandDefinition("[Community].[usp_SaveAnnouncement]", new
                {
                    Id = parsedId,
                    PropertyIdOrKey = announcement.PropertyId,
                    announcement.Title,
                    announcement.Message,
                    announcement.Category,
                    announcement.Priority,
                    announcement.TargetAudience,
                    announcement.PublishedBy,
                    announcement.IsPinned,
                    Status = string.IsNullOrWhiteSpace(announcement.Status) ? "Published" : announcement.Status.Trim(),
                    ScheduledAt = scheduledUtc
                }, commandType: CommandType.StoredProcedure, cancellationToken: ct));
        }

        public async Task<PortalAnnouncementEntity?> PublishAnnouncementNowAsync(int id, CancellationToken ct = default)
        {
            await using var conn = await _connectionFactory.CreateOpenConnectionAsync(ct);
            return await conn.QuerySingleOrDefaultAsync<PortalAnnouncementEntity>(
                new CommandDefinition("[Community].[usp_PublishAnnouncementNow]", new { Id = id }, commandType: CommandType.StoredProcedure, cancellationToken: ct));
        }

        public async Task<int> PublishDueAnnouncementsAsync(CancellationToken ct = default)
        {
            await using var conn = await _connectionFactory.CreateOpenConnectionAsync(ct);
            return await conn.ExecuteScalarAsync<int>(
                new CommandDefinition("[Community].[usp_PublishDueAnnouncements]", commandType: CommandType.StoredProcedure, cancellationToken: ct));
        }

        public async Task<bool> DeleteAnnouncementAsync(string id, CancellationToken ct = default)
        {
            await using var conn = await _connectionFactory.CreateOpenConnectionAsync(ct);
            var affected = await conn.ExecuteScalarAsync<int>(
                new CommandDefinition("[Community].[usp_DeleteAnnouncement]", new { IdOrKey = id }, commandType: CommandType.StoredProcedure, cancellationToken: ct));
            return affected > 0;
        }

        public async Task<List<PortalNotificationEntity>> GetNotificationsAsync(string? targetPortal, string? propertyId, int limit, CancellationToken ct = default)
        {
            await using var conn = await _connectionFactory.CreateOpenConnectionAsync(ct);
            var rows = await conn.QueryAsync<PortalNotificationEntity>(
                new CommandDefinition("[Auth].[usp_GetNotifications]", new { TargetPortal = targetPortal, PropertyIdOrKey = propertyId, Limit = limit > 0 ? limit : 50 }, commandType: CommandType.StoredProcedure, cancellationToken: ct));
            return rows.ToList();
        }

        public async Task<PortalNotificationEntity> AddNotificationAsync(PortalNotificationEntity notification, CancellationToken ct = default)
        {
            await using var conn = await _connectionFactory.CreateOpenConnectionAsync(ct);
            return await conn.QuerySingleAsync<PortalNotificationEntity>(
                new CommandDefinition("[Auth].[usp_AddNotification]", new
                {
                    PropertyIdOrKey = notification.PropertyId,
                    notification.TargetPortal,
                    notification.Title,
                    notification.Message,
                    notification.NotificationType,
                    notification.RelatedType,
                    notification.RelatedId
                }, commandType: CommandType.StoredProcedure, cancellationToken: ct));
        }

        public async Task<bool> MarkNotificationReadAsync(string id, CancellationToken ct = default)
        {
            await using var conn = await _connectionFactory.CreateOpenConnectionAsync(ct);
            var affected = await conn.ExecuteScalarAsync<int>(
                new CommandDefinition("[Auth].[usp_MarkNotificationRead]", new { IdOrKey = id }, commandType: CommandType.StoredProcedure, cancellationToken: ct));
            return affected > 0;
        }

        private static int? ParseFlatId(string? flatId)
        {
            if (string.IsNullOrWhiteSpace(flatId)) return null;
            var clean = flatId.Trim();
            if (clean.StartsWith("flat-", StringComparison.OrdinalIgnoreCase))
            {
                clean = clean.Substring(5).Trim();
            }
            return int.TryParse(clean, out var parsed) && parsed > 0 ? parsed : null;
        }

        public async Task<List<PortalResidentDto>> GetResidentsAsync(string? propertyId, string? flatId = null, CancellationToken ct = default)
        {
            await using var conn = await _connectionFactory.CreateOpenConnectionAsync(ct);
            var rows = (await conn.QueryAsync<PortalResidentDto>(
                new CommandDefinition("[Property].[usp_GetResidents]", new { PropertyIdOrKey = propertyId }, commandType: CommandType.StoredProcedure, cancellationToken: ct))).ToList();
            var parsedFlatId = ParseFlatId(flatId);
            if (parsedFlatId.HasValue)
            {
                var target = parsedFlatId.Value.ToString();
                rows = rows.Where(r => string.Equals(r.FlatId, target, StringComparison.OrdinalIgnoreCase)).ToList();
            }
            return rows;
        }

        public async Task<PortalResidentDto> SaveResidentAsync(PortalResidentDto resident, CancellationToken ct = default)
        {
            await using var conn = await _connectionFactory.CreateOpenConnectionAsync(ct);
            var parsedFlatId = ParseFlatId(resident.FlatId);
            if (parsedFlatId.HasValue)
            {
                const string sql = @"
SET NOCOUNT ON;
IF NOT EXISTS (SELECT 1 FROM [Property].[Flats] WHERE [Id] = @FlatId AND [IsDeleted] = 0)
BEGIN
    RAISERROR(N'FlatId not found.', 16, 1);
    RETURN;
END

INSERT INTO [Property].[Residents] ([FlatId], [ResidentType], [FullName], [Phone], [Email], [TenancyId], [IsActive], [CreatedBy], [UpdatedBy])
VALUES (@FlatId, ISNULL(NULLIF(LTRIM(RTRIM(@ResidentType)), N''), N'Member'), @FullName, ISNULL(@Phone, N''), @Email, @TenancyId, 1, N'WebAPI', N'WebAPI');

DECLARE @NewId INT = SCOPE_IDENTITY();

DECLARE @CleanPhone NVARCHAR(50) = REPLACE(REPLACE(REPLACE(REPLACE(REPLACE(REPLACE(LTRIM(RTRIM(ISNULL(@Phone, N''))), N' ', N''), N'+', N''), N'-', N''), N'(', N''), N')', N''), N'.', N'');
IF LEN(@CleanPhone) >= 10 AND @CleanPhone NOT LIKE N'%[^0-9]%'
BEGIN
    DECLARE @Last10 NVARCHAR(10) = RIGHT(@CleanPhone, 10);
    DECLARE @ResEmail NVARCHAR(250) = COALESCE(NULLIF(LTRIM(RTRIM(@Email)), N''), CONCAT(N'resident.', @Last10, N'@beeproperty.com'));
    IF NOT EXISTS (
        SELECT 1 FROM [Auth].[Users]
        WHERE [IsDeleted] = 0
          AND ([Username] = @Last10 OR [Email] = @ResEmail OR RIGHT(REPLACE(REPLACE(REPLACE(LTRIM(RTRIM(ISNULL([Phone], N''))), N' ', N''), N'+', N''), N'-', N''), 10) = @Last10)
    )
    BEGIN
        INSERT INTO [Auth].[Users] ([Username], [Email], [PasswordHash], [Salt], [FullName], [Role], [Phone], [Title], [IsActive], [CreatedBy], [UpdatedBy])
        VALUES (@Last10, @ResEmail, N'8d969eef6ecad3c29a3a629280e686cf0c3f5d5a86aff3ca12020c923adc6c92', N'default_salt', @FullName, N'RESIDENT', @Last10, ISNULL(NULLIF(LTRIM(RTRIM(@ResidentType)), N''), N'Resident'), 1, N'WebAPI', N'WebAPI');
    END
END

SELECT
    CAST(r.[Id] AS NVARCHAR(50)) AS [Id],
    CAST(p.[Id] AS NVARCHAR(50)) AS [PropertyId],
    p.[Name] AS [PropertyName],
    b.[Code] AS [BlockCode],
    b.[Name] AS [BlockName],
    f.[FloorNumber],
    CAST(fl.[Id] AS NVARCHAR(50)) AS [FlatId],
    fl.[FlatNumber],
    r.[ResidentType],
    r.[FullName],
    r.[Phone],
    r.[Email],
    CAST(r.[TenancyId] AS NVARCHAR(50)) AS [TenancyId],
    r.[IsActive]
FROM [Property].[Residents] r
INNER JOIN [Property].[Flats] fl ON fl.[Id] = r.[FlatId]
INNER JOIN [Property].[Floors] f ON f.[Id] = fl.[FloorId]
INNER JOIN [Property].[Blocks] b ON b.[Id] = f.[BlockId]
INNER JOIN [Property].[Properties] p ON p.[Id] = b.[PropertyId]
WHERE r.[Id] = @NewId;";
                return await conn.QuerySingleAsync<PortalResidentDto>(
                    new CommandDefinition(sql, new
                    {
                        FlatId = parsedFlatId.Value,
                        resident.ResidentType,
                        resident.FullName,
                        resident.Phone,
                        resident.Email,
                        TenancyId = int.TryParse(resident.TenancyId, out var tid) ? tid : (int?)null
                    }, commandType: CommandType.Text, cancellationToken: ct));
            }

            return await conn.QuerySingleAsync<PortalResidentDto>(
                new CommandDefinition("[Property].[usp_SaveResident]", new
                {
                    PropertyIdOrKey = resident.PropertyId,
                    resident.FlatNumber,
                    resident.ResidentType,
                    resident.FullName,
                    resident.Phone,
                    resident.Email
                }, commandType: CommandType.StoredProcedure, cancellationToken: ct));
        }

        public async Task<List<PortalFlatTenancyDto>> GetFlatTenanciesAsync(string? propertyId, string? flatId = null, string? status = null, CancellationToken ct = default)
        {
            await using var conn = await _connectionFactory.CreateOpenConnectionAsync(ct);
            var parsedFlatId = ParseFlatId(flatId);
            var rows = await conn.QueryAsync<PortalFlatTenancyDto>(
                new CommandDefinition("[Property].[usp_GetFlatTenancies]", new
                {
                    PropertyIdOrKey = propertyId,
                    FlatId = parsedFlatId,
                    Status = status
                }, commandType: CommandType.StoredProcedure, cancellationToken: ct));
            return rows.ToList();
        }

        public async Task<PortalFlatTenancyDto?> RequestFlatTenancyAsync(PortalFlatTenancyDto request, CancellationToken ct = default)
        {
            await using var conn = await _connectionFactory.CreateOpenConnectionAsync(ct);
            var parsedFlatId = ParseFlatId(request.FlatId);
            return await conn.QueryFirstOrDefaultAsync<PortalFlatTenancyDto>(
                new CommandDefinition("[Property].[usp_RequestFlatTenancy]", new
                {
                    PropertyIdOrKey = request.PropertyId,
                    FlatId = parsedFlatId,
                    request.FlatNumber,
                    request.OwnerUserId,
                    request.OwnerName,
                    request.OwnerPhone,
                    ActionType = string.IsNullOrWhiteSpace(request.ActionType) ? "ADD_TENANT" : request.ActionType,
                    request.PreviousTenancyId,
                    request.TenantName,
                    request.TenantPhone,
                    request.TenantEmail,
                    request.LeaseStartDate,
                    request.LeaseEndDate,
                    request.Notes
                }, commandType: CommandType.StoredProcedure, cancellationToken: ct));
        }

        public async Task<bool> ReviewFlatTenancyAsync(string id, string status, string? reviewedBy, string? reviewNotes, CancellationToken ct = default)
        {
            await using var conn = await _connectionFactory.CreateOpenConnectionAsync(ct);
            var affected = await conn.ExecuteScalarAsync<int>(
                new CommandDefinition("[Property].[usp_ReviewFlatTenancy]", new
                {
                    IdOrKey = id,
                    Status = status,
                    ReviewedBy = reviewedBy,
                    ReviewNotes = reviewNotes
                }, commandType: CommandType.StoredProcedure, cancellationToken: ct));
            return affected > 0;
        }

        public async Task<bool> DeleteResidentAsync(string id, CancellationToken ct = default)
        {
            await using var conn = await _connectionFactory.CreateOpenConnectionAsync(ct);
            var affected = await conn.ExecuteScalarAsync<int>(
                new CommandDefinition("[Property].[usp_DeleteResident]", new { IdOrKey = id }, commandType: CommandType.StoredProcedure, cancellationToken: ct));
            return affected > 0;
        }

        public async Task<List<PortalVehicleEntity>> GetVehiclesAsync(string? propertyId, string? flatNumber, CancellationToken ct = default)
        {
            await using var conn = await _connectionFactory.CreateOpenConnectionAsync(ct);
            var rows = await conn.QueryAsync<PortalVehicleEntity>(
                new CommandDefinition("[Property].[usp_GetVehicles]", new { PropertyIdOrKey = propertyId, FlatNumber = flatNumber }, commandType: CommandType.StoredProcedure, cancellationToken: ct));
            return rows.ToList();
        }

        public async Task<PortalVehicleEntity> SaveVehicleAsync(PortalVehicleEntity vehicle, CancellationToken ct = default)
        {
            await using var conn = await _connectionFactory.CreateOpenConnectionAsync(ct);
            return await conn.QuerySingleAsync<PortalVehicleEntity>(
                new CommandDefinition("[Property].[usp_SaveVehicle]", new
                {
                    PropertyIdOrKey = vehicle.PropertyId,
                    vehicle.FlatNumber,
                    vehicle.VehicleNumber,
                    vehicle.VehicleType,
                    vehicle.MakeModel,
                    vehicle.Color,
                    vehicle.ParkingSlot
                }, commandType: CommandType.StoredProcedure, cancellationToken: ct));
        }

        public async Task<bool> DeleteVehicleAsync(string id, CancellationToken ct = default)
        {
            await using var conn = await _connectionFactory.CreateOpenConnectionAsync(ct);
            var affected = await conn.ExecuteScalarAsync<int>(
                new CommandDefinition("[Property].[usp_DeleteVehicle]", new { IdOrKey = id }, commandType: CommandType.StoredProcedure, cancellationToken: ct));
            return affected > 0;
        }

        public async Task<List<PortalPetEntity>> GetPetsAsync(string? propertyId, string? flatNumber, CancellationToken ct = default)
        {
            await using var conn = await _connectionFactory.CreateOpenConnectionAsync(ct);
            var rows = await conn.QueryAsync<PortalPetEntity>(
                new CommandDefinition("[Property].[usp_GetPets]", new { PropertyIdOrKey = propertyId, FlatNumber = flatNumber }, commandType: CommandType.StoredProcedure, cancellationToken: ct));
            return rows.ToList();
        }

        public async Task<PortalPetEntity> SavePetAsync(PortalPetEntity pet, CancellationToken ct = default)
        {
            await using var conn = await _connectionFactory.CreateOpenConnectionAsync(ct);
            return await conn.QuerySingleAsync<PortalPetEntity>(
                new CommandDefinition("[Property].[usp_SavePet]", new
                {
                    PropertyIdOrKey = pet.PropertyId,
                    pet.FlatNumber,
                    pet.PetName,
                    pet.Species,
                    pet.Breed,
                    pet.AgeYears,
                    pet.VaccinationStatus
                }, commandType: CommandType.StoredProcedure, cancellationToken: ct));
        }

        public async Task<bool> DeletePetAsync(string id, CancellationToken ct = default)
        {
            await using var conn = await _connectionFactory.CreateOpenConnectionAsync(ct);
            var affected = await conn.ExecuteScalarAsync<int>(
                new CommandDefinition("[Property].[usp_DeletePet]", new { IdOrKey = id }, commandType: CommandType.StoredProcedure, cancellationToken: ct));
            return affected > 0;
        }

        public async Task<List<PortalMaintenanceDueEntity>> GetMaintenanceDuesAsync(string? propertyId, CancellationToken ct = default)
        {
            await using var conn = await _connectionFactory.CreateOpenConnectionAsync(ct);
            var rows = await conn.QueryAsync<PortalMaintenanceDueEntity>(
                new CommandDefinition("[Property].[usp_GetMaintenanceDues]", new { PropertyIdOrKey = propertyId }, commandType: CommandType.StoredProcedure, cancellationToken: ct));
            return rows.ToList();
        }

        public async Task<bool> PayMaintenanceDueAsync(string id, string paymentMethod, string? transactionRef, CancellationToken ct = default)
        {
            await using var conn = await _connectionFactory.CreateOpenConnectionAsync(ct);
            var affected = await conn.ExecuteScalarAsync<int>(
                new CommandDefinition("[Property].[usp_PayMaintenanceDue]", new { IdOrKey = id, PaymentMethod = paymentMethod, TransactionRef = transactionRef }, commandType: CommandType.StoredProcedure, cancellationToken: ct));
            return affected > 0;
        }

        public async Task<List<PortalRegistrationRequestEntity>> GetRegistrationRequestsAsync(string? propertyId, CancellationToken ct = default)
        {
            await using var conn = await _connectionFactory.CreateOpenConnectionAsync(ct);
            var rows = await conn.QueryAsync<PortalRegistrationRequestEntity>(
                new CommandDefinition("[Property].[usp_GetRegistrationRequests]", new { PropertyIdOrKey = propertyId }, commandType: CommandType.StoredProcedure, cancellationToken: ct));
            return rows.ToList();
        }

        public async Task<PortalRegistrationRequestEntity> SaveRegistrationRequestAsync(PortalRegistrationRequestEntity req, CancellationToken ct = default)
        {
            await using var conn = await _connectionFactory.CreateOpenConnectionAsync(ct);
            return await conn.QuerySingleAsync<PortalRegistrationRequestEntity>(
                new CommandDefinition("[Property].[usp_SaveRegistrationRequest]", new
                {
                    PropertyIdOrKey = req.PropertyId,
                    req.FlatNumber,
                    req.FullName,
                    req.ResidentType,
                    req.Phone,
                    req.Email,
                    req.Notes
                }, commandType: CommandType.StoredProcedure, cancellationToken: ct));
        }

        public async Task<bool> ReviewRegistrationRequestAsync(string id, string status, string? reviewedBy, string? notes, CancellationToken ct = default)
        {
            await using var conn = await _connectionFactory.CreateOpenConnectionAsync(ct);
            var affected = await conn.ExecuteScalarAsync<int>(
                new CommandDefinition("[Property].[usp_ReviewRegistrationRequest]", new { IdOrKey = id, Status = status, ReviewedBy = reviewedBy, Notes = notes }, commandType: CommandType.StoredProcedure, cancellationToken: ct));
            return affected > 0;
        }

        public async Task<List<PortalGovernanceMemberEntity>> GetGovernanceMembersAsync(string? agencyId, CancellationToken ct = default)
        {
            await using var conn = await _connectionFactory.CreateOpenConnectionAsync(ct);
            var rows = await conn.QueryAsync<PortalGovernanceMemberEntity>(
                new CommandDefinition("[Agency].[usp_GetGovernanceMembers]", new { AgencyIdOrKey = agencyId }, commandType: CommandType.StoredProcedure, cancellationToken: ct));
            return rows.ToList();
        }

        public async Task<PortalGovernanceMemberEntity> SaveGovernanceMemberAsync(PortalGovernanceMemberEntity member, CancellationToken ct = default)
        {
            await using var conn = await _connectionFactory.CreateOpenConnectionAsync(ct);
            return await conn.QuerySingleAsync<PortalGovernanceMemberEntity>(
                new CommandDefinition("[Agency].[usp_SaveGovernanceMember]", new
                {
                    AgencyIdOrKey = member.AgencyId,
                    PropertyIdOrKey = member.PropertyId,
                    member.Level,
                    member.BlockCode,
                    member.Name,
                    member.Role,
                    member.Email,
                    member.Phone,
                    member.Office,
                    member.Shift,
                    member.Scope,
                    member.Status
                }, commandType: CommandType.StoredProcedure, cancellationToken: ct));
        }

        public async Task<bool> DeleteGovernanceMemberAsync(string id, CancellationToken ct = default)
        {
            await using var conn = await _connectionFactory.CreateOpenConnectionAsync(ct);
            var affected = await conn.ExecuteScalarAsync<int>(
                new CommandDefinition("[Agency].[usp_DeleteGovernanceMember]", new { IdOrKey = id }, commandType: CommandType.StoredProcedure, cancellationToken: ct));
            return affected > 0;
        }

        public async Task<List<PortalGovernanceMemberEntity>> GetAuthUsersAsync(CancellationToken ct = default)
        {
            await using var conn = await _connectionFactory.CreateOpenConnectionAsync(ct);
            const string sql = @"
                SELECT
                    CAST(Id AS NVARCHAR(50)) AS Id,
                    COALESCE(NULLIF(FullName, ''), Username) AS Name,
                    COALESCE(NULLIF(Title, ''), Role) AS Role,
                    Email,
                    Phone,
                    Role AS Level,
                    CASE WHEN IsActive = 1 THEN 'Active' ELSE 'Inactive' END AS Status
                FROM Auth.Users
                WHERE IsDeleted = 0 AND IsActive = 1
                ORDER BY Id ASC;";
            var rows = await conn.QueryAsync<PortalGovernanceMemberEntity>(new CommandDefinition(sql, cancellationToken: ct));
            return rows.ToList();
        }
    }
}
