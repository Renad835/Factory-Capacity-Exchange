using System.ComponentModel.DataAnnotations;

namespace factorycapacityexchange.DTOs
{
    public class UpdateFactoryVerificationDto
    {
        [Required]
        [StringLength(30)]
        public string VerificationStatus { get; set; } = null!;
    }
}
