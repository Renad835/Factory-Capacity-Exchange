using System.ComponentModel.DataAnnotations;

namespace factorycapacityexchange.DTOs
{
    public class UpdateFactoryDto
    {
        [Required]
        [StringLength(150)]
        public string FactoryName { get; set; } = null!;

        [StringLength(100)]
        public string? City { get; set; }

        [StringLength(250)]
        public string? Address { get; set; }

        [StringLength(500)]
        public string? Description { get; set; }
    }
}
