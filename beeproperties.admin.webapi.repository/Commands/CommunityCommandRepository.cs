using Microsoft.EntityFrameworkCore;
using beeproperties.admin.webapi.repository.Commands.Interface;
using beeproperties.admin.webapi.repository.Context;
using beeproperties.admin.webapi.repository.Entities;

namespace beeproperties.admin.webapi.repository.Commands
{
    public class CommunityCommandRepository : ICommunityCommandRepository
    {
        private readonly BeePropertiesDbContext _dbContext;

        public CommunityCommandRepository(BeePropertiesDbContext dbContext)
        {
            _dbContext = dbContext;
        }

        public async Task<CommunityEntity> AddAsync(CommunityEntity entity, CancellationToken cancellationToken = default)
        {
            var db = new CommunityDbEntity
            {
                Name = entity.Name,
                Location = string.IsNullOrWhiteSpace(entity.City) ? entity.Address : $"{entity.City}, {entity.State}",
                TotalProperties = entity.TotalApartments,
                ActiveAgencies = 0,
                Status = "Active",
                CreatedAt = DateTime.UtcNow
            };

            foreach (var am in entity.Amenities)
            {
                db.Amenities.Add(new CommunityAmenityDbEntity
                {
                    Name = am.Name,
                    Description = am.Desc,
                    Icon = am.Icon,
                    Status = "Available",
                    CreatedAt = DateTime.UtcNow
                });
            }

            _dbContext.Communities.Add(db);
            await _dbContext.SaveChangesAsync(cancellationToken);

            entity.Id = db.Id.ToString();
            entity.CreatedAt = db.CreatedAt;
            return entity;
        }

        public async Task<CommunityEntity?> UpdateAsync(CommunityEntity entity, CancellationToken cancellationToken = default)
        {
            if (!int.TryParse(entity.Id, out var numId)) return null;

            var db = await _dbContext.Communities
                .Include(c => c.Amenities)
                .FirstOrDefaultAsync(c => !c.IsDeleted && c.Id == numId, cancellationToken);

            if (db == null) return null;

            db.Name = entity.Name;
            db.Location = string.IsNullOrWhiteSpace(entity.City) ? entity.Address : $"{entity.City}, {entity.State}";
            db.TotalProperties = entity.TotalApartments;
            db.UpdatedAt = DateTime.UtcNow;

            await _dbContext.SaveChangesAsync(cancellationToken);
            entity.UpdatedAt = db.UpdatedAt;
            return entity;
        }

        public async Task<bool> DeleteAsync(string id, CancellationToken cancellationToken = default)
        {
            if (!int.TryParse(id, out var numId)) return false;

            var db = await _dbContext.Communities.FirstOrDefaultAsync(c => !c.IsDeleted && c.Id == numId, cancellationToken);
            if (db == null) return false;

            db.IsDeleted = true;
            db.UpdatedAt = DateTime.UtcNow;
            await _dbContext.SaveChangesAsync(cancellationToken);
            return true;
        }
    }
}
