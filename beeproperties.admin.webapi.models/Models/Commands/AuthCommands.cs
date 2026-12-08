namespace beeproperties.admin.webapi.models.Models.Commands
{
    public class LoginCommand
    {
        public string? Identifier { get; set; }
        public string? Username { get; set; }
        public string? Email { get; set; }
        public string? Phone { get; set; }
        public string Password { get; set; } = string.Empty;

        public string ResolvedIdentifier =>
            !string.IsNullOrWhiteSpace(Email) ? Email.Trim()
            : !string.IsNullOrWhiteSpace(Phone) ? Phone.Trim()
            : !string.IsNullOrWhiteSpace(Identifier) ? Identifier.Trim()
            : (Username ?? string.Empty).Trim();
    }

    public class OtpLoginCommand
    {
        public string Phone { get; set; } = string.Empty;
        public string Otp { get; set; } = string.Empty;
    }

    public class JwtSettings
    {
        public string Secret { get; set; } = "bee_super_secret_jwt_key_change_in_production_2026";
        public string RefreshSecret { get; set; } = "bee_refresh_secret_key_change_in_production_2026";
        public int ExpiresHours { get; set; } = 8;
        public int RefreshExpiresDays { get; set; } = 7;
    }

    public class UpdateAdminProfileCommand
    {
        public string Name { get; set; } = string.Empty;
        public string Email { get; set; } = string.Empty;
        public string? Phone { get; set; }
        public string? Title { get; set; }
        public string? BearerToken { get; set; }
    }

    public class ChangeAdminPasswordCommand
    {
        public string CurrentPassword { get; set; } = string.Empty;
        public string NewPassword { get; set; } = string.Empty;
        public string ConfirmPassword { get; set; } = string.Empty;
        public string? BearerToken { get; set; }
    }

    public class CreateActivityCommand
    {
        public string ActivityType { get; set; } = "property";
        public string Title { get; set; } = string.Empty;
        public string Description { get; set; } = string.Empty;
        public string? Icon { get; set; } = "CheckCircle2";
        public string? EntityId { get; set; }
    }
}
