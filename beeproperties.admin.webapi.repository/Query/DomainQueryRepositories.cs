using Microsoft.EntityFrameworkCore;
using beeproperties.admin.webapi.repository.Context;
using beeproperties.admin.webapi.repository.Entities;
using beeproperties.admin.webapi.repository.Query.Interface;

namespace beeproperties.admin.webapi.repository.Query
{
    public class PropertyQueryRepository : IPropertyQueryRepository
    {
        private readonly BeePropertiesDbContext _dbContext;

        public PropertyQueryRepository(BeePropertiesDbContext dbContext)
        {
            _dbContext = dbContext;
        }

        public async Task<List<PropertyEntity>> GetAllAsync(CancellationToken cancellationToken = default)
        {
            var list = await _dbContext.Properties
                .AsNoTracking()
                .Include(p => p.Blocks)
                    .ThenInclude(b => b.Floors)
                        .ThenInclude(f => f.Flats)
                            .ThenInclude(fl => fl.Residents)
                .Include(p => p.Documents)
                .Include(p => p.RwaAssociation)
                    .ThenInclude(r => r!.Committee)
                .Where(p => !p.IsDeleted)
                .OrderByDescending(p => p.Id)
                .ToListAsync(cancellationToken);

            return list.Select(p => p.ToEntity()).ToList();
        }

        public async Task<PropertyEntity?> GetByIdAsync(string id, CancellationToken cancellationToken = default)
        {
            if (string.IsNullOrWhiteSpace(id)) return null;

            var query = _dbContext.Properties
                .AsNoTracking()
                .Include(p => p.Blocks)
                    .ThenInclude(b => b.Floors)
                        .ThenInclude(f => f.Flats)
                            .ThenInclude(fl => fl.Residents)
                .Include(p => p.Documents)
                .Include(p => p.RwaAssociation)
                    .ThenInclude(r => r!.Committee)
                .Where(p => !p.IsDeleted);

            PropertyDbEntity? db = int.TryParse(id, out var numId)
                ? await query.FirstOrDefaultAsync(p => p.Id == numId, cancellationToken)
                : await query.FirstOrDefaultAsync(p => p.Code == id || p.Guid.ToString() == id, cancellationToken);

            return db?.ToEntity();
        }

        public async Task<bool> ExistsAsync(string id, CancellationToken cancellationToken = default)
        {
            if (string.IsNullOrWhiteSpace(id)) return false;
            if (int.TryParse(id, out var numId))
            {
                return await _dbContext.Properties.AnyAsync(p => !p.IsDeleted && p.Id == numId, cancellationToken);
            }
            return await _dbContext.Properties.AnyAsync(p => !p.IsDeleted && (p.Code == id || p.Guid.ToString() == id), cancellationToken);
        }
    }

    public class MaintenanceQueryRepository : IMaintenanceQueryRepository
    {
        private readonly BeePropertiesDbContext _dbContext;

        public MaintenanceQueryRepository(BeePropertiesDbContext dbContext)
        {
            _dbContext = dbContext;
        }

        public async Task<List<MaintenanceRequestEntity>> GetAllAsync(CancellationToken cancellationToken = default)
        {
            var requests = await _dbContext.MaintenanceRequests
                .AsNoTracking()
                .Include(m => m.AssignedPersonnel)
                .Include(m => m.Feedback)
                .Where(m => !m.IsDeleted)
                .OrderByDescending(m => m.Id)
                .ToListAsync(cancellationToken);

            return await MapRequestsAsync(requests, cancellationToken);
        }

        public async Task<MaintenanceRequestEntity?> GetByIdAsync(string id, CancellationToken cancellationToken = default)
        {
            if (!int.TryParse(id, out var numId)) return null;

            var db = await _dbContext.MaintenanceRequests
                .AsNoTracking()
                .Include(m => m.AssignedPersonnel)
                .Include(m => m.Feedback)
                .FirstOrDefaultAsync(m => !m.IsDeleted && m.Id == numId, cancellationToken);

            if (db == null) return null;
            var mapped = await MapRequestsAsync(new List<MaintenanceRequestDbEntity> { db }, cancellationToken);
            return mapped.FirstOrDefault();
        }

        public async Task<List<MaintenanceRequestEntity>> GetByPropertyIdAsync(string propertyId, CancellationToken cancellationToken = default)
        {
            if (!int.TryParse(propertyId, out var propId)) return new List<MaintenanceRequestEntity>();

            var requests = await _dbContext.MaintenanceRequests
                .AsNoTracking()
                .Include(m => m.AssignedPersonnel)
                .Include(m => m.Feedback)
                .Where(m => !m.IsDeleted && m.PropertyId == propId)
                .OrderByDescending(m => m.Id)
                .ToListAsync(cancellationToken);

            return await MapRequestsAsync(requests, cancellationToken);
        }

        public async Task<List<MaintenanceRequestEntity>> GetByAgencyIdAsync(string agencyId, CancellationToken cancellationToken = default)
        {
            if (!int.TryParse(agencyId, out var agId)) return new List<MaintenanceRequestEntity>();

            var requests = await _dbContext.MaintenanceRequests
                .AsNoTracking()
                .Include(m => m.AssignedPersonnel)
                .Include(m => m.Feedback)
                .Where(m => !m.IsDeleted && m.AssignedAgencyId == agId)
                .OrderByDescending(m => m.Id)
                .ToListAsync(cancellationToken);

            return await MapRequestsAsync(requests, cancellationToken);
        }

        private async Task<List<MaintenanceRequestEntity>> MapRequestsAsync(List<MaintenanceRequestDbEntity> requests, CancellationToken cancellationToken)
        {
            if (requests.Count == 0) return new List<MaintenanceRequestEntity>();

            var propNames = await _dbContext.Properties.AsNoTracking()
                .Where(p => !p.IsDeleted)
                .ToDictionaryAsync(p => p.Id, p => p.Name, cancellationToken);

            var blockNames = await _dbContext.Blocks.AsNoTracking()
                .Where(b => !b.IsDeleted)
                .ToDictionaryAsync(b => b.Id, b => b.Name, cancellationToken);

            var agencyNames = await _dbContext.Agencies.AsNoTracking()
                .Where(a => !a.IsDeleted)
                .ToDictionaryAsync(a => a.Id, a => a.Name, cancellationToken);

            return requests.Select(m => new MaintenanceRequestEntity
            {
                Id = m.Id.ToString(),
                TicketNumber = m.TicketNumber,
                Title = m.Title,
                Description = m.Description,
                Category = m.Category,
                Priority = m.Priority,
                Status = m.Status,
                ReportedDate = m.ReportedDate.ToString("yyyy-MM-dd"),
                ApartmentId = m.PropertyId.ToString(),
                ApartmentName = propNames.TryGetValue(m.PropertyId, out var pName) ? pName : string.Empty,
                BlockId = m.BlockId?.ToString(),
                BlockName = m.BlockId.HasValue && blockNames.TryGetValue(m.BlockId.Value, out var bName) ? bName : null,
                FloorId = m.FloorId?.ToString(),
                FlatNumber = m.FlatNumber,
                LocationDescription = m.LocationDescription,
                AssignedAgencyId = m.AssignedAgencyId?.ToString(),
                AssignedAgencyName = m.AssignedAgencyId.HasValue && agencyNames.TryGetValue(m.AssignedAgencyId.Value, out var aName) ? aName : null,
                AssignedPersonnel = m.AssignedPersonnel.Select(p => p.PersonnelName).ToList(),
                ScheduledDate = m.ScheduledDate?.ToString("yyyy-MM-dd"),
                ScheduledTime = m.ScheduledTimeSlot,
                ResolutionNotes = m.ResolutionNotes,
                CompletedDate = m.CompletedDate?.ToString("yyyy-MM-dd"),
                AdminFeedback = m.Feedback.Select(f => new MaintenanceFeedbackEntity
                {
                    Id = f.Id.ToString(),
                    MaintenanceRequestId = m.Id.ToString(),
                    AdminName = f.AdminName,
                    Message = f.Message,
                    Timestamp = f.Timestamp,
                    Status = f.Status
                }).ToList(),
                CreatedAt = m.CreatedAt,
                UpdatedAt = m.UpdatedAt,
                IsDeleted = m.IsDeleted
            }).ToList();
        }
    }

    public class SecurityQueryRepository : ISecurityQueryRepository
    {
        private readonly BeePropertiesDbContext _dbContext;

        public SecurityQueryRepository(BeePropertiesDbContext dbContext)
        {
            _dbContext = dbContext;
        }

        public async Task<List<SecurityDeploymentEntity>> GetAllAsync(CancellationToken cancellationToken = default)
        {
            var list = await _dbContext.SecurityDeployments
                .AsNoTracking()
                .Include(s => s.Personnel)
                .Where(s => !s.IsDeleted)
                .OrderByDescending(s => s.Id)
                .ToListAsync(cancellationToken);

            return await MapDeploymentsAsync(list, cancellationToken);
        }

        public async Task<SecurityDeploymentEntity?> GetByIdAsync(string id, CancellationToken cancellationToken = default)
        {
            if (!int.TryParse(id, out var numId)) return null;

            var db = await _dbContext.SecurityDeployments
                .AsNoTracking()
                .Include(s => s.Personnel)
                .FirstOrDefaultAsync(s => !s.IsDeleted && s.Id == numId, cancellationToken);

            if (db == null) return null;
            var mapped = await MapDeploymentsAsync(new List<SecurityDeploymentDbEntity> { db }, cancellationToken);
            return mapped.FirstOrDefault();
        }

        public async Task<List<SecurityDeploymentEntity>> GetByPropertyIdAsync(string propertyId, CancellationToken cancellationToken = default)
        {
            if (!int.TryParse(propertyId, out var propId)) return new List<SecurityDeploymentEntity>();

            var list = await _dbContext.SecurityDeployments
                .AsNoTracking()
                .Include(s => s.Personnel)
                .Where(s => !s.IsDeleted && s.PropertyId == propId)
                .OrderByDescending(s => s.Id)
                .ToListAsync(cancellationToken);

            return await MapDeploymentsAsync(list, cancellationToken);
        }

        private async Task<List<SecurityDeploymentEntity>> MapDeploymentsAsync(List<SecurityDeploymentDbEntity> list, CancellationToken cancellationToken)
        {
            if (list.Count == 0) return new List<SecurityDeploymentEntity>();

            var propNames = await _dbContext.Properties.AsNoTracking()
                .Where(p => !p.IsDeleted)
                .ToDictionaryAsync(p => p.Id, p => p.Name, cancellationToken);

            var agencyNames = await _dbContext.Agencies.AsNoTracking()
                .Where(a => !a.IsDeleted)
                .ToDictionaryAsync(a => a.Id, a => a.Name, cancellationToken);

            return list.Select(d => new SecurityDeploymentEntity
            {
                Id = d.Id.ToString(),
                ApartmentId = d.PropertyId.ToString(),
                ApartmentName = propNames.TryGetValue(d.PropertyId, out var pName) ? pName : string.Empty,
                AgencyId = d.AgencyId.ToString(),
                AgencyName = agencyNames.TryGetValue(d.AgencyId, out var aName) ? aName : string.Empty,
                BlockName = d.ZoneName,
                Shift = d.Shift,
                RequiredGuards = d.RequiredGuards,
                AllocatedGuards = d.AllocatedGuards,
                PersonnelNames = d.Personnel.Select(p => p.GuardName).ToList(),
                StartDate = d.StartDate.ToString("yyyy-MM-dd"),
                EndDate = d.EndDate?.ToString("yyyy-MM-dd"),
                Status = d.Status,
                CreatedAt = d.CreatedAt,
                UpdatedAt = d.UpdatedAt,
                IsDeleted = d.IsDeleted
            }).ToList();
        }
    }

    public class SettingsQueryRepository : ISettingsQueryRepository
    {
        private readonly BeePropertiesDbContext _dbContext;

        public SettingsQueryRepository(BeePropertiesDbContext dbContext)
        {
            _dbContext = dbContext;
        }

        public async Task<List<ServiceCategoryEntity>> GetServiceCategoriesAsync(CancellationToken cancellationToken = default)
        {
            var list = await _dbContext.ServiceCategories
                .AsNoTracking()
                .Where(c => !c.IsDeleted)
                .OrderBy(c => c.Id)
                .ToListAsync(cancellationToken);

            return list.Select(c => new ServiceCategoryEntity
            {
                Id = c.Id.ToString(),
                Name = c.Name,
                Description = c.Description ?? string.Empty,
                Status = c.Status,
                CreatedAt = c.CreatedAt,
                UpdatedAt = c.UpdatedAt,
                IsDeleted = c.IsDeleted
            }).ToList();
        }

        public async Task<ServiceCategoryEntity?> GetServiceCategoryByIdAsync(string id, CancellationToken cancellationToken = default)
        {
            if (!int.TryParse(id, out var numId)) return null;

            var c = await _dbContext.ServiceCategories
                .AsNoTracking()
                .FirstOrDefaultAsync(x => !x.IsDeleted && x.Id == numId, cancellationToken);

            if (c == null) return null;
            return new ServiceCategoryEntity
            {
                Id = c.Id.ToString(),
                Name = c.Name,
                Description = c.Description ?? string.Empty,
                Status = c.Status,
                CreatedAt = c.CreatedAt,
                UpdatedAt = c.UpdatedAt,
                IsDeleted = c.IsDeleted
            };
        }

        public async Task<List<string>> GetLookupsAsync(string group, CancellationToken cancellationToken = default)
        {
            return await _dbContext.MasterLookups
                .AsNoTracking()
                .Where(l => !l.IsDeleted && l.IsActive && l.LookupGroup == group)
                .OrderBy(l => l.DisplayOrder)
                .Select(l => l.LookupValue)
                .ToListAsync(cancellationToken);
        }

        public async Task<AppPreferencesEntity> GetPreferencesAsync(CancellationToken cancellationToken = default)
        {
            var db = await _dbContext.AppPreferences.AsNoTracking().FirstOrDefaultAsync(p => !p.IsDeleted, cancellationToken);
            if (db == null)
            {
                return new AppPreferencesEntity { Id = "1", Theme = "light" };
            }

            return new AppPreferencesEntity
            {
                Id = db.Id.ToString(),
                AdminUserId = db.AdminUserId?.ToString(),
                Theme = db.Theme,
                PreferencesJson = db.PreferencesJson
            };
        }
    }

    public class AuthQueryRepository : IAuthQueryRepository
    {
        private readonly BeePropertiesDbContext _dbContext;

        public AuthQueryRepository(BeePropertiesDbContext dbContext)
        {
            _dbContext = dbContext;
        }

        public async Task<AdminUserEntity?> GetUserByUsernameAsync(string username, CancellationToken cancellationToken = default)
        {
            var db = await _dbContext.Users
                .AsNoTracking()
                .FirstOrDefaultAsync(u => !u.IsDeleted && u.IsActive &&
                    (u.Username == username || u.Email == username), cancellationToken);

            return db == null ? null : MapUser(db);
        }

        public async Task<AdminUserEntity?> GetUserByIdAsync(string id, CancellationToken cancellationToken = default)
        {
            if (!int.TryParse(id, out var numId)) return null;
            var db = await _dbContext.Users
                .AsNoTracking()
                .FirstOrDefaultAsync(u => !u.IsDeleted && u.Id == numId, cancellationToken);

            return db == null ? null : MapUser(db);
        }

        public async Task<List<ActivityEntity>> GetRecentActivitiesAsync(int limit = 10, string? type = null, CancellationToken cancellationToken = default)
        {
            var query = _dbContext.Activities.AsNoTracking();
            if (!string.IsNullOrWhiteSpace(type))
            {
                query = query.Where(a => a.ActivityType == type);
            }

            var list = await query
                .OrderByDescending(a => a.Timestamp)
                .Take(limit)
                .ToListAsync(cancellationToken);

            return list.Select(a => new ActivityEntity
            {
                Id = a.Id.ToString(),
                ActivityType = a.ActivityType,
                Title = a.Title,
                Description = a.Description,
                Time = FormatRelativeTime(a.Timestamp),
                Icon = a.Icon,
                EntityId = a.EntityId,
                Timestamp = a.Timestamp
            }).ToList();
        }

        private static AdminUserEntity MapUser(UserDbEntity db) => new()
        {
            Id = db.Id.ToString(),
            Username = db.Username,
            Email = db.Email,
            PasswordHash = db.PasswordHash,
            Salt = db.Salt,
            FullName = db.FullName,
            Role = db.Role,
            Initials = db.Initials ?? "SA",
            Phone = db.Phone ?? string.Empty,
            Title = db.Title ?? string.Empty,
            LastLoginAt = db.LastLoginAt,
            IsActive = db.IsActive,
            CreatedAt = db.CreatedAt,
            UpdatedAt = db.UpdatedAt
        };

        private static string FormatRelativeTime(DateTime utcTime)
        {
            var diff = DateTime.UtcNow - utcTime;
            if (diff.TotalMinutes < 1) return "Just now";
            if (diff.TotalMinutes < 60) return $"{(int)diff.TotalMinutes}m ago";
            if (diff.TotalHours < 24) return $"{(int)diff.TotalHours}h ago";
            return utcTime.ToString("yyyy-MM-dd");
        }
    }
}
