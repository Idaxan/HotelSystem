using System.ComponentModel.DataAnnotations;

namespace HotelSystem.Models.ViewModels
{
    public class RegisterViewModel
    {
        [Required]
        [Display(Name = "First Name")]
        public string FirstName { get; set; } = string.Empty; // Fixed

        [Required]
        [Display(Name = "Last Name")]
        public string LastName { get; set; } = string.Empty; // Fixed

        [Required]
        [EmailAddress]
        public string Email { get; set; } = string.Empty; // Fixed

        [Required]
        [Phone]
        public string Phone { get; set; } = string.Empty; // Fixed

        [Required]
        public string Username { get; set; } = string.Empty; // Fixed

        [Required]
        [DataType(DataType.Password)]
        public string Password { get; set; } = string.Empty; // Fixed

        [DataType(DataType.Password)]
        [Display(Name = "Confirm password")]
        [Compare("Password", ErrorMessage = "The passwords do not match.")]
        public string ConfirmPassword { get; set; } = string.Empty; // Fixed

        [Required]
        [Display(Name = "Document ID")]
        public string DocumentId { get; set; } = string.Empty; // Fixed
    }
}