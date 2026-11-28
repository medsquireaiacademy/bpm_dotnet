using Microsoft.EntityFrameworkCore;
using beeproperties.admin.webapi.repository.Context;
using beeproperties.admin.webapi.repository.Entities;
using beeproperties.admin.webapi.repository.Query.Interface;

namespace beeproperties.admin.webapi.repository.Query
{
    public class AgencyQueryRepository : IAgencyQueryRepository
    {
        private readonly BeePropertiesDbContext _dbContext;

        public AgencyQueryRepository(BeePropertiesDbContext dbContext)
        {
            _dbContext = dbContext;
        }

        public async Task<List<AgencyEntity>> GetAllAsync(CancellationToken cancellationToken = default)
        {
            var agencies = await _dbContext.Agencies
                .AsNoTracking()
                .Include(a => a.Personnel)
                .Include(a => a.Services)
                .Include(a => a.Documents)
                .Include(a => a.PropertyAssignments)
                .Include(a => a.ApprovalHistory)
                .Where(a => !a.IsDeleted)
                .OrderByDescending(a => a.Id)
                .ToListAsync(cancellationToken);

            return agencies.Select(a => a.ToEntity()).ToList();
        }

        public async Task<AgencyEntity?> GetByIdAsync(string id, CancellationToken cancellationToken = default)
        {
            if (string.IsNullOrWhiteSpace(id)) return null;

            var query = _dbContext.Agencies
                .AsNoTracking()
                .Include(a => a.Personnel)
                .Include(a => a.Services)
                .Include(a => a.Documents)
                .Include(a => a.PropertyAssignments)
                .Include(a => a.ApprovalHistory)
                .Where(a => !a.IsDeleted);

            AgencyDbEntity? db = int.TryParse(id, out var numId)
                ? await query.FirstOrDefaultAsync(a => a.Id == numId, cancellationToken)
                : await query.FirstOrDefaultAsync(
                    a => a.AgencyCode == id || a.RegistrationRefNumber == id || a.Guid.ToString() == id,
                    cancellationToken);

            return db?.ToEntity();
        }

        public async Task<bool> ExistsAsync(string id, CancellationToken cancellationToken = default)
        {
            if (string.IsNullOrWhiteSpace(id)) return false;

            if (int.TryParse(id, out var numId))
            {
                return await _dbContext.Agencies.AnyAsync(a => !a.IsDeleted && a.Id == numId, cancellationToken);
            }

            return await _dbContext.Agencies.AnyAsync(
                a => !a.IsDeleted && (a.AgencyCode == id || a.RegistrationRefNumber == id || a.Guid.ToString() == id),
                cancellationToken);
        }
    }
}
