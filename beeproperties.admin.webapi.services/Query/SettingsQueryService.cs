using beeproperties.admin.webapi.models.DTO.Response;
using beeproperties.admin.webapi.models.Models.Query;
using beeproperties.admin.webapi.repository.Query.Interface;
using beeproperties.admin.webapi.services.Commands;
using beeproperties.admin.webapi.services.Query.Interface;

namespace beeproperties.admin.webapi.services.Query
{
    public class SettingsQueryService : ISettingsQueryService
    {
        private readonly ISettingsQueryRepository _queryRepository;

        public SettingsQueryService(ISettingsQueryRepository queryRepository)
        {
            _queryRepository = queryRepository;
        }

        public async Task<List<ServiceCategoryDto>> GetAllServiceCategoriesAsync(GetAllServiceCategoriesQuery query, CancellationToken cancellationToken = default)
        {
            var entities = await _queryRepository.GetServiceCategoriesAsync(cancellationToken);
            var filtered = entities.AsEnumerable();

            if (!string.IsNullOrWhiteSpace(query.Status))
            {
                filtered = filtered.Where(c => c.Status.Equals(query.Status.Trim(), StringComparison.OrdinalIgnoreCase));
            }

            if (!string.IsNullOrWhiteSpace(query.SearchTerm))
            {
                var term = query.SearchTerm.Trim().ToLowerInvariant();
                filtered = filtered.Where(c => c.Name.ToLowerInvariant().Contains(term) || c.Description.ToLowerInvariant().Contains(term));
            }

            return filtered.Select(SettingsCommandService.MapCategoryToDto).ToList();
        }

        public async Task<List<IssueCategoryDto>> GetIssueCategoriesAsync(GetIssueCategoriesQuery query, CancellationToken cancellationToken = default)
        {
            var categories = await _queryRepository.GetIssueCategoriesAsync(cancellationToken);
            var subCategories = await _queryRepository.GetIssueSubCategoriesAsync(null, cancellationToken);

            var filteredCats = categories.AsEnumerable();
            if (!string.IsNullOrWhiteSpace(query.Status))
            {
                filteredCats = filteredCats.Where(c => c.Status.Equals(query.Status.Trim(), StringComparison.OrdinalIgnoreCase));
            }
            if (!string.IsNullOrWhiteSpace(query.SearchTerm))
            {
                var term = query.SearchTerm.Trim().ToLowerInvariant();
                filteredCats = filteredCats.Where(c => c.Name.ToLowerInvariant().Contains(term) || c.Description.ToLowerInvariant().Contains(term));
            }

            var subLookup = subCategories
                .Where(s => string.IsNullOrWhiteSpace(query.Status) || s.Status.Equals(query.Status.Trim(), StringComparison.OrdinalIgnoreCase))
                .GroupBy(s => s.IssueCategoryId)
                .ToDictionary(
                    g => g.Key,
                    g => g.OrderBy(s => s.DisplayOrder).Select(s => new IssueSubCategoryDto
                    {
                        Id = s.Id,
                        Guid = s.Guid,
                        IssueCategoryId = s.IssueCategoryId,
                        Name = s.Name,
                        Description = s.Description,
                        DisplayOrder = s.DisplayOrder,
                        Status = s.Status
                    }).ToList()
                );

            return filteredCats.OrderBy(c => c.DisplayOrder).Select(c => new IssueCategoryDto
            {
                Id = c.Id,
                Guid = c.Guid,
                Name = c.Name,
                Description = c.Description,
                DisplayOrder = c.DisplayOrder,
                Status = c.Status,
                SubCategories = subLookup.TryGetValue(c.Id, out var subs) ? subs : new List<IssueSubCategoryDto>()
            }).ToList();
        }

        public async Task<List<IssueSubCategoryDto>> GetIssueSubCategoriesAsync(GetIssueSubCategoriesQuery query, CancellationToken cancellationToken = default)
        {
            int? catId = query.IssueCategoryId;
            if (!catId.HasValue && !string.IsNullOrWhiteSpace(query.CategoryName))
            {
                var categories = await _queryRepository.GetIssueCategoriesAsync(cancellationToken);
                var matched = categories.FirstOrDefault(c => c.Name.Equals(query.CategoryName.Trim(), StringComparison.OrdinalIgnoreCase));
                if (matched == null) return new List<IssueSubCategoryDto>();
                if (int.TryParse(matched.Id, out var parsedId)) catId = parsedId;
            }

            var subs = await _queryRepository.GetIssueSubCategoriesAsync(catId, cancellationToken);
            if (!string.IsNullOrWhiteSpace(query.Status))
            {
                subs = subs.Where(s => s.Status.Equals(query.Status.Trim(), StringComparison.OrdinalIgnoreCase)).ToList();
            }

            return subs.Select(s => new IssueSubCategoryDto
            {
                Id = s.Id,
                Guid = s.Guid,
                IssueCategoryId = s.IssueCategoryId,
                Name = s.Name,
                Description = s.Description,
                DisplayOrder = s.DisplayOrder,
                Status = s.Status
            }).ToList();
        }

        public async Task<MasterLookupsDto> GetMasterLookupsAsync(GetMasterLookupsQuery query, CancellationToken cancellationToken = default)
        {
            var dto = new MasterLookupsDto
            {
                ServiceCategories = await _queryRepository.GetLookupsAsync("ServiceCategories", cancellationToken),
                PropertyTypes = await _queryRepository.GetLookupsAsync("PropertyTypes", cancellationToken),
                PropertyStatuses = await _queryRepository.GetLookupsAsync("PropertyStatuses", cancellationToken),
                BusinessTypes = await _queryRepository.GetLookupsAsync("BusinessTypes", cancellationToken),
                AgentTypes = await _queryRepository.GetLookupsAsync("AgentTypes", cancellationToken),
                PreferredContactMethods = await _queryRepository.GetLookupsAsync("PreferredContactMethods", cancellationToken),
                RegistrationStatuses = await _queryRepository.GetLookupsAsync("RegistrationStatuses", cancellationToken),
                AssignmentTypes = await _queryRepository.GetLookupsAsync("AssignmentTypes", cancellationToken),
                AssignmentStatuses = await _queryRepository.GetLookupsAsync("AssignmentStatuses", cancellationToken),
                ApprovalDecisions = await _queryRepository.GetLookupsAsync("ApprovalDecisions", cancellationToken),
                PropertyDocumentCategories = await _queryRepository.GetLookupsAsync("PropertyDocumentCategories", cancellationToken),
                AgencyDocumentTypes = await _queryRepository.GetLookupsAsync("AgencyDocumentTypes", cancellationToken),
                RwaRoles = await _queryRepository.GetLookupsAsync("RwaRoles", cancellationToken)
            };

            return dto;
        }

        public async Task<AppPreferencesDto> GetAppPreferencesAsync(GetAppPreferencesQuery query, CancellationToken cancellationToken = default)
        {
            var prefs = await _queryRepository.GetPreferencesAsync(cancellationToken);
            return SettingsCommandService.MapPreferencesToDto(prefs);
        }
    }
}
