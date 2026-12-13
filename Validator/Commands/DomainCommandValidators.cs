using beeproperties.admin.webapi.models.Models.Commands;
using FluentValidation;

namespace beeproperties.admin.webapi.Validator.Commands
{
    public class CreateMaintenanceTicketCommandValidator : AbstractValidator<CreateMaintenanceTicketCommand>
    {
        public CreateMaintenanceTicketCommandValidator()
        {
            When(x => !string.Equals(x.Status?.Trim(), "Draft", StringComparison.OrdinalIgnoreCase), () =>
            {
                RuleFor(x => x.Title)
                    .NotEmpty().WithMessage("Title is required.")
                    .MaximumLength(250).WithMessage("Title cannot exceed 250 characters.");

                RuleFor(x => x.Category)
                    .NotEmpty().WithMessage("Category is required.");
            });

            RuleFor(x => x.Title)
                .MaximumLength(250).WithMessage("Title cannot exceed 250 characters.");

            RuleFor(x => x.ApartmentId)
                .NotEmpty().WithMessage("Apartment ID is required.");
        }
    }

    public class AllocateAgencyToMaintenanceCommandValidator : AbstractValidator<AllocateAgencyToMaintenanceCommand>
    {
        public AllocateAgencyToMaintenanceCommandValidator()
        {
            RuleFor(x => x.MaintenanceId)
                .NotEmpty().WithMessage("Maintenance ID is required.");

            RuleFor(x => x.AgencyId)
                .NotEmpty().WithMessage("Agency ID is required.");
        }
    }

    public class CreateSecurityDeploymentCommandValidator : AbstractValidator<CreateSecurityDeploymentCommand>
    {
        public CreateSecurityDeploymentCommandValidator()
        {
            RuleFor(x => x.ApartmentId)
                .NotEmpty().WithMessage("Apartment ID is required.");

            RuleFor(x => x.AgencyId)
                .NotEmpty().WithMessage("Agency ID is required.");

            RuleFor(x => x.Shift)
                .NotEmpty().WithMessage("Shift is required.");
        }
    }

    public class CreateServiceCategoryCommandValidator : AbstractValidator<CreateServiceCategoryCommand>
    {
        public CreateServiceCategoryCommandValidator()
        {
            RuleFor(x => x.Name)
                .NotEmpty().WithMessage("Category name is required.");
        }
    }

    public class LoginCommandValidator : AbstractValidator<LoginCommand>
    {
        public LoginCommandValidator()
        {
            RuleFor(x => x.ResolvedIdentifier)
                .NotEmpty().WithMessage("Email address or mobile number is required.")
                .Must(IsEmailOrMobile).WithMessage("Please enter a valid email address or mobile number.");

            RuleFor(x => x.Password)
                .NotEmpty().WithMessage("Password is required.");
        }

        private static bool IsEmailOrMobile(string? value)
        {
            if (string.IsNullOrWhiteSpace(value)) return false;
            var trimmed = value.Trim();
            if (trimmed.Contains('@'))
            {
                return System.Text.RegularExpressions.Regex.IsMatch(trimmed, @"^[^\s@]+@[^\s@]+\.[^\s@]+$");
            }
            var digits = new string(trimmed.Where(char.IsDigit).ToArray());
            return digits.Length >= 10 && digits.Length <= 15 && trimmed.All(c => char.IsDigit(c) || c == '+' || c == '-' || c == ' ' || c == '(' || c == ')' || c == '.');
        }
    }

    public class ChangeAdminPasswordCommandValidator : AbstractValidator<ChangeAdminPasswordCommand>
    {
        public ChangeAdminPasswordCommandValidator()
        {
            RuleFor(x => x.CurrentPassword)
                .NotEmpty().WithMessage("Current password is required.");

            RuleFor(x => x.NewPassword)
                .NotEmpty().WithMessage("New password is required.")
                .MinimumLength(6).WithMessage("New password must be at least 6 characters.");

            RuleFor(x => x.ConfirmPassword)
                .Equal(x => x.NewPassword).WithMessage("Confirm password must match new password.");
        }
    }
}
