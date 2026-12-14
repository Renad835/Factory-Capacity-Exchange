using System.ComponentModel.DataAnnotations;

namespace factorycapacityexchange.DTOs
{
    public class LoginDto
    {
        [Required]
        [EmailAddress]
        [StringLength(150)]
        public string Email { get; set; } = null!;

        [Required]
        [StringLength(128, MinimumLength = 8)]
        public string Password { get; set; } = null!;
    }
}
