using System.ComponentModel.DataAnnotations;

namespace factorycapacityexchange.DTOs
{
    public class CreateMessageDto
    {
        [Required]
        public string Content { get; set; } = null!;
    }
}
