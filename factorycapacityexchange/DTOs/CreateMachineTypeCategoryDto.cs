using System.ComponentModel.DataAnnotations;

namespace factorycapacityexchange.DTOs
{
    public class CreateMachineTypeCategoryDto
    {
        [Required]
        [StringLength(100)]
        public string MachineType { get; set; } = null!;

        [Range(1, int.MaxValue)]
        public int CategoryId { get; set; }
    }
}
