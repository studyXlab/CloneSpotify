using System.ComponentModel.DataAnnotations;

namespace CloneSpotify.ViewModels
{
    public class LoginViewModel
    {
        [Required(ErrorMessage = "Please enter your Spotify username or email address.")]
        public string EmailOrUsername { get; set; } = string.Empty;

        [Required(ErrorMessage = "Please enter your password.")]
        [DataType(DataType.Password)]
        public string Password { get; set; } = string.Empty;

        public bool RememberMe { get; set; } = true;
        public string? ReturnUrl { get; set; }
    }

    public class RegisterViewModel
    {
        [Required(ErrorMessage = "You need to enter your email.")]
        [EmailAddress(ErrorMessage = "This email is invalid. Make sure it's written like example@email.com.")]
        public string Email { get; set; } = string.Empty;

        [Required(ErrorMessage = "You need to enter a password.")]
        [MinLength(6, ErrorMessage = "Your password must be at least 6 characters long.")]
        [DataType(DataType.Password)]
        public string Password { get; set; } = string.Empty;

        [Required(ErrorMessage = "Enter a name for your profile.")]
        public string DisplayName { get; set; } = string.Empty;

        public string Country { get; set; } = "Ukraine";
    }

    public class AccountManageViewModel
    {
        public string UserName { get; set; } = string.Empty;

        [Required(ErrorMessage = "Email is required.")]
        [EmailAddress(ErrorMessage = "Enter a valid email address.")]
        public string Email { get; set; } = string.Empty;

        [Required(ErrorMessage = "Display name is required.")]
        public string DisplayName { get; set; } = string.Empty;

        public string Country { get; set; } = "Ukraine";
        public string PlanName { get; set; } = "Spotify Free";
        public string AvatarUrl { get; set; } = string.Empty;

        [DataType(DataType.Password)]
        public string? CurrentPassword { get; set; }

        [DataType(DataType.Password)]
        public string? NewPassword { get; set; }

        [DataType(DataType.Password)]
        public string? ConfirmNewPassword { get; set; }

        public string? StatusMessage { get; set; }
        public string? ErrorMessage { get; set; }
    }
}