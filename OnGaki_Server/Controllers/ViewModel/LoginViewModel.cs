using System.ComponentModel.DataAnnotations;

namespace OnGaki_Server.Controllers.ViewModel
{
    public class LoginViewModel
    {
        [Required(ErrorMessage = "Enter email")]
        [Display(Name = "Email")]
        public string Email { get; set; }

        [Required(ErrorMessage = "Enter password")]
        [DataType(DataType.Password)]
        [Display(Name = "Password")]
        public string Password { get; set; }

        [Display(Name = "Remember me")]
        public bool RemeberMe { get; set; }
        public string? ReturnUrl { get; set; }
    }
}
