using System.ComponentModel.DataAnnotations;

namespace factorycapacityexchange.DTOs
{
    public class CreateQuotationDto
    {
        [Range(1, int.MaxValue)]
        public int RequestId { get; set; }

        [Range(typeof(decimal), "0.01", "9999999999999999.99")]
        public decimal Price { get; set; }

        [Range(1, int.MaxValue)]
        public int DeliveryDays { get; set; }

        [StringLength(500)]
        public string? Notes { get; set; }
    }
}
