using beeproperties.admin.webapi.models.DTO.Response;
using beeproperties.admin.webapi.models.Models.Commands;
using beeproperties.admin.webapi.models.Models.Query;
using beeproperties.admin.webapi.repository.Query.Interface;
using beeproperties.admin.webapi.services.Commands;
using beeproperties.admin.webapi.services.Query.Interface;

namespace beeproperties.admin.webapi.services.Query
{
    public class AuthQueryService : IAuthQueryService
    {
        private readonly IAuthQueryRepository _queryRepository;
        private readonly JwtSettings _jwtSettings;

        public AuthQueryService(IAuthQueryRepository queryRepository, JwtSettings? jwtSettings = null)
        {
            _queryRepository = queryRepository;
            _jwtSettings = jwtSettings ?? new JwtSettings();
        }

        public async Task<AdminUserDto?> GetCurrentUserAsync(GetCurrentUserQuery query, CancellationToken cancellationToken = default)
        {
            if (!string.IsNullOrWhiteSpace(query.BearerToken))
            {
                var claims = AuthCommandService.TryVerifyJwt(query.BearerToken, _jwtSettings.Secret);
                if (claims == null)
                {
                    return null;
                }

                string? ClaimStr(string key) =>
                    claims.TryGetValue(key, out var el) && el.ValueKind == System.Text.Json.JsonValueKind.String
                        ? el.GetString()
                        : null;

                var userId = ClaimStr("userId") ?? ClaimStr("id") ?? string.Empty;
                var email = ClaimStr("email") ?? ClaimStr("username") ?? string.Empty;

                var sqlUser = !string.IsNullOrWhiteSpace(userId) && int.TryParse(userId, out _)
                    ? await _queryRepository.GetUserByIdAsync(userId, cancellationToken)
                    : null;
                if (sqlUser == null && !string.IsNullOrWhiteSpace(email))
                {
                    sqlUser = await _queryRepository.GetUserByUsernameAsync(email, cancellationToken);
                }

                if (sqlUser != null)
                {
                    var dto = AuthCommandService.MapUserToDto(sqlUser);
                    dto.PropertyId = ClaimStr("propertyId") ?? "1";
                    dto.HouseholdId = ClaimStr("householdId");
                    dto.FlatNumber = ClaimStr("flatNumber");
                    dto.ApartmentName = ClaimStr("apartmentName");
                    return dto;
                }

                return new AdminUserDto
                {
                    Id = userId,
                    UserId = userId,
                    Username = ClaimStr("username") ?? email,
                    Email = email,
                    Name = ClaimStr("name") ?? "Resident",
                    Role = ClaimStr("role") ?? "RESIDENT",
                    Initials = "RS",
                    PropertyId = ClaimStr("propertyId") ?? "1",
                    HouseholdId = ClaimStr("householdId"),
                    FlatNumber = ClaimStr("flatNumber"),
                    ApartmentName = ClaimStr("apartmentName")
                };
            }

            var user = await _queryRepository.GetUserByUsernameAsync("admin", cancellationToken) ??
                       await _queryRepository.GetUserByIdAsync("usr-admin-01", cancellationToken);

            return user == null ? null : AuthCommandService.MapUserToDto(user);
        }

        public async Task<List<ActivityDto>> GetRecentActivitiesAsync(GetRecentActivitiesQuery query, CancellationToken cancellationToken = default)
        {
            var entities = await _queryRepository.GetRecentActivitiesAsync(query.Limit, query.Type, cancellationToken);

            return entities.Select(e =>
            {
                var diff = DateTime.UtcNow - e.Timestamp;
                string timeText;
                if (diff.TotalMinutes < 1) timeText = "Just now";
                else if (diff.TotalMinutes < 60) timeText = $"{(int)diff.TotalMinutes}m ago";
                else if (diff.TotalHours < 24) timeText = $"{(int)diff.TotalHours}h ago";
                else timeText = $"{(int)diff.TotalDays}d ago";

                return new ActivityDto
                {
                    Id = e.Id,
                    Type = e.Type,
                    Title = e.Title,
                    Description = e.Description,
                    Time = timeText,
                    Icon = e.Icon,
                    Timestamp = e.Timestamp.ToString("o")
                };
            }).ToList();
        }
    }
}
