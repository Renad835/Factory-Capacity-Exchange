using System.ComponentModel.DataAnnotations;

namespace factorycapacityexchange.DTOs
{
    public class CreateMachineAvailabilityDto
    {
        public DateOnly StartDate { get; set; }

        public DateOnly EndDate { get; set; }

        [Range(typeof(decimal), "0.01", "999999.99")]
        public decimal AvailableHours { get; set; }

        [Range(typeof(decimal), "0.01", "9999999999999999.99")]
        public decimal PricePerHour { get; set; }
    }
}
