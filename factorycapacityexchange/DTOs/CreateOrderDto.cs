using System.ComponentModel.DataAnnotations;

namespace factorycapacityexchange.DTOs
{
    public class CreateOrderDto
    {
        [Range(1, int.MaxValue)]
        public int QuotationId { get; set; }
    }
}
