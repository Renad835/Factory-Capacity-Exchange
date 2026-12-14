using System.ComponentModel.DataAnnotations;

namespace factorycapacityexchange.DTOs
{
    public class UpdateOrderStatusDto
    {
        [Required]
        [StringLength(30)]
        public string Status { get; set; } = null!;

        [StringLength(500)]
        public string? Notes { get; set; }
    }
}
