using System.ComponentModel.DataAnnotations;

namespace GroceryStore.Models
{
    public class RegisterViewModel : IValidatableObject
    {
        [Required(ErrorMessage = "Email is required")]
        [EmailAddress(ErrorMessage = "Invalid email format")]
        public string Email { get; set; } = string.Empty;

        [Required(ErrorMessage = "Full name is required")]
        [Display(Name = "Full name")]
        public string FullName { get; set; } = string.Empty;

        [Required(ErrorMessage = "Password is required")]
        [StringLength(100, MinimumLength = 6, ErrorMessage = "Password must be at least 6 characters")]
        [DataType(DataType.Password)]
        public string Password { get; set; } = string.Empty;

        [DataType(DataType.Password)]
        [Display(Name = "Confirm password")]
        [Compare("Password", ErrorMessage = "Passwords do not match")]
        public string ConfirmPassword { get; set; } = string.Empty;

        public bool RegisterAsAdmin { get; set; }

        [Display(Name = "Admin invite code")]
        public string? AdminInviteCode { get; set; }

        // Conditional validation for Admin Invite Code
        public IEnumerable<ValidationResult> Validate(ValidationContext validationContext)
        {
            if (RegisterAsAdmin && string.IsNullOrWhiteSpace(AdminInviteCode))
            {
                yield return new ValidationResult(
                    "Admin invite code is required when registering as an admin",
                    new[] { nameof(AdminInviteCode) }
                );
            }
        }
    }
}
