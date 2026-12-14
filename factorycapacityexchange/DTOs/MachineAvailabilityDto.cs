namespace factorycapacityexchange.DTOs
{
    public class MachineAvailabilityDto
    {
        public int AvailabilityId { get; set; }

        public int MachineId { get; set; }

        public DateOnly StartDate { get; set; }

        public DateOnly EndDate { get; set; }

        public decimal AvailableHours { get; set; }

        public decimal PricePerHour { get; set; }
    }
}
