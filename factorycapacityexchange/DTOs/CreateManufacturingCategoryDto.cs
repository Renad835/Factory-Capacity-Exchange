using System.ComponentModel.DataAnnotations;

namespace factorycapacityexchange.DTOs
{
    public class CreateManufacturingCategoryDto
    {
        [Required]
        [StringLength(100)]
        public string CategoryName { get; set; } = null!;

        [StringLength(300)]
        public string? Description { get; set; }
    }
}
