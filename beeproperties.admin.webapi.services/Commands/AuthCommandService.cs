using System.Security.Cryptography;
using System.Text;
using System.Text.Json;
using beeproperties.admin.webapi.models.DTO.Response;
using beeproperties.admin.webapi.models.Models.Commands;
using beeproperties.admin.webapi.repository.Commands.Interface;
using beeproperties.admin.webapi.repository.Entities;
using beeproperties.admin.webapi.repository.Portal;
using beeproperties.admin.webapi.repository.Query.Interface;
using beeproperties.admin.webapi.services.Commands.Interface;

namespace beeproperties.admin.webapi.services.Commands
{
    public class AuthCommandService : IAuthCommandService
    {
        private readonly IAuthCommandRepository _commandRepository;
        private readonly IAuthQueryRepository _queryRepository;
        private readonly IPortalRepository? _portalRepository;
        private readonly JwtSettings _jwtSettings;

        public AuthCommandService(
            IAuthCommandRepository commandRepository,
            IAuthQueryRepository queryRepository,
            JwtSettings? jwtSettings = null,
            IPortalRepository? portalRepository = null)
        {
            _commandRepository = commandRepository;
            _queryRepository = queryRepository;
            _jwtSettings = jwtSettings ?? new JwtSettings();
            _portalRepository = portalRepository;
        }

        public async Task<AuthResponseDto?> LoginAsync(LoginCommand command, CancellationToken cancellationToken = default)
        {
            var identifier = command.ResolvedIdentifier;
            if (string.IsNullOrWhiteSpace(identifier) || string.IsNullOrEmpty(command.Password))
            {
                return null;
            }

            var user = await _queryRepository.GetUserByEmailOrPhoneAsync(identifier, cancellationToken);
            if (user == null)
            {
                return null;
            }

            if (!VerifyPassword(command.Password, user))
            {
                return null;
            }

            user.LastLoginAt = DateTime.UtcNow;
            await _commandRepository.UpdateUserAsync(user, cancellationToken);

            return await IssueAuthResponseAsync(user, null, isTransientResident: false, cancellationToken);
        }

        public async Task<AuthResponseDto?> OtpLoginAsync(OtpLoginCommand command, CancellationToken cancellationToken = default)
        {
            var digits = ExtractLast10Digits(command.Phone);
            if (digits.Length < 10 || !string.Equals(command.Otp?.Trim(), "123456", StringComparison.Ordinal))
            {
                return null;
            }

            var user = await _queryRepository.GetUserByUsernameAsync(digits, cancellationToken);

            PortalResidentDto? matchedResident = null;
            if (_portalRepository != null)
            {
                var residents = await _portalRepository.GetResidentsAsync(null, cancellationToken);
                matchedResident = residents.FirstOrDefault(r =>
                    r.IsActive && string.Equals(ExtractLast10Digits(r.Phone), digits, StringComparison.Ordinal));
            }

            if (user == null)
            {
                if (matchedResident == null)
                {
                    return null;
                }

                var transientUser = new AdminUserEntity
                {
                    Id = $"res-{matchedResident.Id}",
                    Username = digits,
                    Email = string.IsNullOrWhiteSpace(matchedResident.Email)
                        ? $"resident.{digits}@beeproperty.com"
                        : matchedResident.Email.Trim(),
                    Name = string.IsNullOrWhiteSpace(matchedResident.FullName)
                        ? $"Resident ({digits})"
                        : matchedResident.FullName.Trim(),
                    Role = "RESIDENT",
                    Phone = digits,
                    Title = "Resident"
                };

                return await IssueAuthResponseAsync(transientUser, matchedResident, isTransientResident: true, cancellationToken);
            }

            user.LastLoginAt = DateTime.UtcNow;
            await _commandRepository.UpdateUserAsync(user, cancellationToken);

            return await IssueAuthResponseAsync(user, matchedResident, isTransientResident: false, cancellationToken);
        }

        private async Task<AuthResponseDto> IssueAuthResponseAsync(
            AdminUserEntity user,
            PortalResidentDto? matchedResident,
            bool isTransientResident,
            CancellationToken cancellationToken)
        {
            if (matchedResident == null && _portalRepository != null)
            {
                var residents = await _portalRepository.GetResidentsAsync(null, cancellationToken);
                var userDigits = ExtractLast10Digits(user.Phone);
                matchedResident = residents.FirstOrDefault(r =>
                    r.IsActive &&
                    ((!string.IsNullOrWhiteSpace(r.Email) && string.Equals(r.Email.Trim(), user.Email.Trim(), StringComparison.OrdinalIgnoreCase)) ||
                     (!string.IsNullOrWhiteSpace(userDigits) && string.Equals(ExtractLast10Digits(r.Phone), userDigits, StringComparison.Ordinal))));
            }

            var propertyId = !string.IsNullOrWhiteSpace(matchedResident?.PropertyId) ? matchedResident.PropertyId : "1";
            var flatNumber = !string.IsNullOrWhiteSpace(matchedResident?.FlatNumber)
                ? matchedResident.FlatNumber
                : (string.Equals(user.Role, "RESIDENT", StringComparison.OrdinalIgnoreCase) ? "202" : null);
            var householdId = !string.IsNullOrWhiteSpace(matchedResident?.FlatId)
                ? $"flat-{matchedResident.FlatId}"
                : (!string.IsNullOrWhiteSpace(flatNumber) ? $"flat-{flatNumber}" : null);
            var apartmentName = !string.IsNullOrWhiteSpace(matchedResident?.PropertyName)
                ? matchedResident.PropertyName
                : "Bee Royal Heights";

            var accessToken = GenerateJwtToken(
                new Dictionary<string, object?>
                {
                    ["userId"] = user.Id,
                    ["id"] = user.Id,
                    ["username"] = user.Username,
                    ["email"] = user.Email,
                    ["name"] = user.Name,
                    ["role"] = user.Role,
                    ["propertyId"] = propertyId,
                    ["householdId"] = householdId,
                    ["flatNumber"] = flatNumber,
                    ["apartmentName"] = apartmentName
                },
                _jwtSettings.Secret,
                TimeSpan.FromHours(_jwtSettings.ExpiresHours));

            var refreshToken = GenerateJwtToken(
                new Dictionary<string, object?>
                {
                    ["userId"] = user.Id,
                    ["email"] = user.Email,
                    ["role"] = user.Role,
                    ["type"] = "refresh"
                },
                _jwtSettings.RefreshSecret,
                TimeSpan.FromDays(_jwtSettings.RefreshExpiresDays));

            if (!isTransientResident && int.TryParse(user.Id, out _))
            {
                await _commandRepository.SaveUserTokenAsync(
                    user.Id,
                    refreshToken,
                    DateTime.UtcNow.AddDays(_jwtSettings.RefreshExpiresDays),
                    cancellationToken);
            }

            await _commandRepository.AddActivityAsync(new ActivityEntity
            {
                Id = $"act-{DateTime.UtcNow.Ticks}",
                Type = "auth",
                Title = $"{user.Role} Signed In",
                Description = $"{user.Name} logged into Bee Properties Portal",
                Icon = "LogIn",
                Timestamp = DateTime.UtcNow
            }, cancellationToken);

            var dto = MapUserToDto(user, accessToken);
            dto.PropertyId = propertyId;
            dto.HouseholdId = householdId;
            dto.FlatNumber = flatNumber;
            dto.ApartmentName = apartmentName;

            return new AuthResponseDto
            {
                Success = true,
                Token = accessToken,
                AccessToken = accessToken,
                RefreshToken = refreshToken,
                User = dto,
                Message = "Authentication successful."
            };
        }

        private async Task<AdminUserEntity?> ResolveUserForSessionAsync(string? bearerToken, CancellationToken cancellationToken)
        {
            if (!string.IsNullOrWhiteSpace(bearerToken))
            {
                var claims = TryVerifyJwt(bearerToken, _jwtSettings.Secret);
                if (claims != null)
                {
                    if (claims.TryGetValue("userId", out var uidEl) && uidEl.ValueKind == JsonValueKind.String)
                    {
                        var byId = await _queryRepository.GetUserByIdAsync(uidEl.GetString()!, cancellationToken);
                        if (byId != null) return byId;
                    }
                    if (claims.TryGetValue("email", out var emailEl) && emailEl.ValueKind == JsonValueKind.String)
                    {
                        var byEmail = await _queryRepository.GetUserByUsernameAsync(emailEl.GetString()!, cancellationToken);
                        if (byEmail != null) return byEmail;
                    }
                }
            }

            return await _queryRepository.GetUserByUsernameAsync("admin", cancellationToken) ??
                   await _queryRepository.GetUserByIdAsync("usr-admin-01", cancellationToken);
        }

        public async Task<AdminUserDto?> UpdateProfileAsync(UpdateAdminProfileCommand command, CancellationToken cancellationToken = default)
        {
            var user = await ResolveUserForSessionAsync(command.BearerToken, cancellationToken);
            if (user == null) return null;

            user.Name = command.Name.Trim();
            user.Email = command.Email.Trim();
            if (command.Phone != null) user.Phone = command.Phone;
            if (command.Title != null) user.Title = command.Title;

            var parts = user.Name.Split(' ', StringSplitOptions.RemoveEmptyEntries);
            user.Initials = parts.Length > 1 ? $"{parts[0][0]}{parts[1][0]}".ToUpper() : user.Name.Substring(0, Math.Min(2, user.Name.Length)).ToUpper();

            var updated = await _commandRepository.UpdateUserAsync(user, cancellationToken);
            return MapUserToDto(updated);
        }

        public async Task<bool> ChangePasswordAsync(ChangeAdminPasswordCommand command, CancellationToken cancellationToken = default)
        {
            var user = await ResolveUserForSessionAsync(command.BearerToken, cancellationToken);
            if (user == null) return false;

            if (!VerifyPassword(command.CurrentPassword, user))
            {
                return false;
            }

            user.PasswordHash = HashPassword(command.NewPassword);
            await _commandRepository.UpdateUserAsync(user, cancellationToken);
            return true;
        }

        public async Task<ActivityDto> CreateActivityAsync(CreateActivityCommand command, CancellationToken cancellationToken = default)
        {
            var entity = new ActivityEntity
            {
                Id = $"act-{DateTime.UtcNow.Ticks}",
                Type = command.ActivityType,
                Title = command.Title,
                Description = command.Description,
                Icon = command.Icon ?? "CheckCircle2",
                Timestamp = DateTime.UtcNow,
                EntityId = command.EntityId
            };

            await _commandRepository.AddActivityAsync(entity, cancellationToken);
            return new ActivityDto
            {
                Id = entity.Id,
                Type = entity.Type,
                Title = entity.Title,
                Description = entity.Description,
                Time = "Just now",
                Icon = entity.Icon,
                Timestamp = entity.Timestamp.ToString("o")
            };
        }

        public static AdminUserDto MapUserToDto(AdminUserEntity u, string? token = null)
        {
            return new AdminUserDto
            {
                Id = u.Id,
                UserId = u.Id,
                Username = u.Username,
                Email = u.Email,
                Name = u.Name,
                Role = u.Role,
                Initials = string.IsNullOrWhiteSpace(u.Initials) ? BuildInitials(u.Name) : u.Initials,
                Phone = u.Phone,
                Title = u.Title,
                Token = token
            };
        }

        public static Dictionary<string, JsonElement>? TryVerifyJwt(string? token, string secret)
        {
            if (string.IsNullOrWhiteSpace(token)) return null;
            var parts = token.Split('.');
            if (parts.Length != 3) return null;

            try
            {
                var signingInput = $"{parts[0]}.{parts[1]}";
                using var hmac = new HMACSHA256(Encoding.UTF8.GetBytes(secret));
                var expectedSig = hmac.ComputeHash(Encoding.UTF8.GetBytes(signingInput));
                var actualSig = Base64UrlDecode(parts[2]);
                if (!CryptographicOperations.FixedTimeEquals(expectedSig, actualSig))
                {
                    return null;
                }

                var payloadJson = Encoding.UTF8.GetString(Base64UrlDecode(parts[1]));
                var claims = JsonSerializer.Deserialize<Dictionary<string, JsonElement>>(payloadJson);
                if (claims == null) return null;

                if (claims.TryGetValue("exp", out var expEl) && expEl.TryGetInt64(out var expUnix))
                {
                    if (DateTimeOffset.UtcNow.ToUnixTimeSeconds() >= expUnix)
                    {
                        return null;
                    }
                }

                return claims;
            }
            catch
            {
                return null;
            }
        }

        private static string GenerateJwtToken(Dictionary<string, object?> claims, string secret, TimeSpan ttl)
        {
            var now = DateTimeOffset.UtcNow;
            var payload = new Dictionary<string, object?>();
            foreach (var kvp in claims)
            {
                if (kvp.Value != null)
                {
                    payload[kvp.Key] = kvp.Value;
                }
            }
            payload["iat"] = now.ToUnixTimeSeconds();
            payload["exp"] = now.Add(ttl).ToUnixTimeSeconds();

            var headerBytes = JsonSerializer.SerializeToUtf8Bytes(new Dictionary<string, string>
            {
                ["alg"] = "HS256",
                ["typ"] = "JWT"
            });
            var payloadBytes = JsonSerializer.SerializeToUtf8Bytes(payload);
            var headerPart = Base64UrlEncode(headerBytes);
            var payloadPart = Base64UrlEncode(payloadBytes);
            var signingInput = $"{headerPart}.{payloadPart}";

            using var hmac = new HMACSHA256(Encoding.UTF8.GetBytes(secret));
            var signatureBytes = hmac.ComputeHash(Encoding.UTF8.GetBytes(signingInput));
            return $"{signingInput}.{Base64UrlEncode(signatureBytes)}";
        }

        private static string Base64UrlEncode(byte[] bytes) =>
            Convert.ToBase64String(bytes).TrimEnd('=').Replace('+', '-').Replace('/', '_');

        private static byte[] Base64UrlDecode(string input)
        {
            var padded = input.Replace('-', '+').Replace('_', '/');
            var mod = padded.Length % 4;
            if (mod > 0) padded = padded.PadRight(padded.Length + (4 - mod), '=');
            return Convert.FromBase64String(padded);
        }

        private static string ExtractLast10Digits(string? phone)
        {
            if (string.IsNullOrWhiteSpace(phone)) return string.Empty;
            var digits = new string(phone.Where(char.IsDigit).ToArray());
            return digits.Length > 10 ? digits[^10..] : digits;
        }

        private static string BuildInitials(string? fullName)
        {
            if (string.IsNullOrWhiteSpace(fullName)) return "BP";
            var parts = fullName.Split(' ', StringSplitOptions.RemoveEmptyEntries);
            return parts.Length > 1
                ? $"{parts[0][0]}{parts[1][0]}".ToUpperInvariant()
                : fullName[..Math.Min(2, fullName.Length)].ToUpperInvariant();
        }

        private static bool VerifyPassword(string plainPassword, AdminUserEntity user)
        {
            if (string.IsNullOrEmpty(plainPassword) || string.IsNullOrWhiteSpace(user.PasswordHash))
            {
                return false;
            }

            var stored = user.PasswordHash.Trim();

            if (stored.StartsWith("$sha256$", StringComparison.OrdinalIgnoreCase))
            {
                var parts = stored.Split('$', StringSplitOptions.RemoveEmptyEntries);
                if (parts.Length == 3)
                {
                    var expectedHex = HashPassword($"{parts[1]}:{plainPassword}");
                    return string.Equals(parts[2], expectedHex, StringComparison.OrdinalIgnoreCase);
                }
            }

            var plainHash = HashPassword(plainPassword);
            if (string.Equals(stored, plainHash, StringComparison.OrdinalIgnoreCase))
            {
                return true;
            }

            if (!string.IsNullOrWhiteSpace(user.Salt) && !string.Equals(user.Salt, "default_salt", StringComparison.OrdinalIgnoreCase))
            {
                var saltedColonHash = HashPassword($"{user.Salt}:{plainPassword}");
                var saltedConcatHash = HashPassword($"{plainPassword}{user.Salt}");
                if (string.Equals(stored, saltedColonHash, StringComparison.OrdinalIgnoreCase) ||
                    string.Equals(stored, saltedConcatHash, StringComparison.OrdinalIgnoreCase))
                {
                    return true;
                }
            }

            return false;
        }

        private static string HashPassword(string password)
        {
            using var sha = SHA256.Create();
            var bytes = sha.ComputeHash(Encoding.UTF8.GetBytes(password));
            return Convert.ToHexString(bytes).ToLowerInvariant();
        }
    }
}
