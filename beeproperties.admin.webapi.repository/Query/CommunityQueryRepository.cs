using Microsoft.EntityFrameworkCore;
using beeproperties.admin.webapi.repository.Context;
using beeproperties.admin.webapi.repository.Entities;
using beeproperties.admin.webapi.repository.Query.Interface;

namespace beeproperties.admin.webapi.repository.Query
{
    public class CommunityQueryRepository : ICommunityQueryRepository
    {
        private readonly BeePropertiesDbContext _dbContext;

        public CommunityQueryRepository(BeePropertiesDbContext dbContext)
        {
            _dbContext = dbContext;
        }

        public async Task<List<CommunityEntity>> GetAllAsync(CancellationToken cancellationToken = default)
        {
            var list = await _dbContext.Communities
                .AsNoTracking()
                .Include(c => c.Amenities)
                .Where(c => !c.IsDeleted)
                .ToListAsync(cancellationToken);

            return list.Select(MapToEntity).ToList();
        }

        public async Task<CommunityEntity?> GetByIdAsync(string id, CancellationToken cancellationToken = default)
        {
            if (!int.TryParse(id, out var numId)) return null;

            var db = await _dbContext.Communities
                .AsNoTracking()
                .Include(c => c.Amenities)
                .FirstOrDefaultAsync(c => !c.IsDeleted && c.Id == numId, cancellationToken);

            return db == null ? null : MapToEntity(db);
        }

        public async Task<bool> ExistsAsync(string id, CancellationToken cancellationToken = default)
        {
            if (!int.TryParse(id, out var numId)) return false;
            return await _dbContext.Communities.AnyAsync(c => !c.IsDeleted && c.Id == numId, cancellationToken);
        }

        private static CommunityEntity MapToEntity(CommunityDbEntity db)
        {
            var parts = (db.Location ?? string.Empty).Split(',', 2, StringSplitOptions.TrimEntries);
            return new CommunityEntity
            {
                Id = db.Id.ToString(),
                Name = db.Name,
                City = parts.Length > 0 ? parts[0] : string.Empty,
                State = parts.Length > 1 ? parts[1] : string.Empty,
                Address = db.Location ?? string.Empty,
                TotalApartments = db.TotalProperties,
                Amenities = db.Amenities.Where(a => !a.IsDeleted).Select(a => new CommunityAmenityEntity
                {
                    Id = a.Id.ToString(),
                    Name = a.Name,
                    Desc = a.Description ?? string.Empty,
                    Icon = a.Icon ?? string.Empty,
                    Category = a.Status
                }).ToList(),
                CreatedAt = db.CreatedAt,
                UpdatedAt = db.UpdatedAt,
                IsDeleted = db.IsDeleted
            };
        }
    }
}
