namespace factorycapacityexchange.DTOs
{
    public class MachineDto
    {
        public int MachineId { get; set; }

        public int FactoryId { get; set; }

        public string FactoryName { get; set; } = null!;

        public string MachineCode { get; set; } = null!;

        public string MachineName { get; set; } = null!;

        public string? MachineType { get; set; }

        public decimal? Capacity { get; set; }

        public string? Manufacturer { get; set; }

        public int? InstallationYear { get; set; }

        public decimal? HealthScore { get; set; }
    }
}
