using System.ComponentModel.DataAnnotations;

namespace factorycapacityexchange.DTOs
{
    public class CreateRatingDto
    {
        [Range(1, 5)]
        public int Score { get; set; }

        [StringLength(500)]
        public string? Review { get; set; }
    }
}
