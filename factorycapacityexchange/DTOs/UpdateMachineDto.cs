using System.ComponentModel.DataAnnotations;

namespace factorycapacityexchange.DTOs
{
    public class UpdateMachineDto
    {
        [Required]
        [StringLength(20)]
        public string MachineCode { get; set; } = null!;

        [Required]
        [StringLength(150)]
        public string MachineName { get; set; } = null!;

        [StringLength(100)]
        public string? MachineType { get; set; }

        [Range(typeof(decimal), "0.01", "9999999999999999.99")]
        public decimal? Capacity { get; set; }

        [StringLength(100)]
        public string? Manufacturer { get; set; }

        [Range(1900, int.MaxValue)]
        public int? InstallationYear { get; set; }
    }
}
