using System.ComponentModel.DataAnnotations;

namespace factorycapacityexchange.DTOs
{
    public class CreateUserDto
    {
        [Required]
        [StringLength(100)]
        public string Name { get; set; } = null!;

        [Required]
        [EmailAddress]
        [StringLength(150)]
        public string Email { get; set; } = null!;

        [Required]
        [StringLength(128, MinimumLength = 8)]
        public string Password { get; set; } = null!;

        [StringLength(20)]
        public string? Phone { get; set; }

        [Required]
        [RegularExpression("^(Company|Factory)$", ErrorMessage = "Role must be Company or Factory.")]
        public string Role { get; set; } = null!;
    }
}
