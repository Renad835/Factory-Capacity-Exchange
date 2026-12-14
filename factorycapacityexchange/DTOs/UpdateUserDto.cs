using System.ComponentModel.DataAnnotations;

namespace factorycapacityexchange.DTOs
{
    public class UpdateUserDto
    {
        [Required]
        [StringLength(100)]
        public string Name { get; set; } = null!;

        [Required]
        [EmailAddress]
        [StringLength(150)]
        public string Email { get; set; } = null!;

        [StringLength(20)]
        public string? Phone { get; set; }
    }
}
