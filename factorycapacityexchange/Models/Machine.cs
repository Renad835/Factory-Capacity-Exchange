using System;
using System.Collections.Generic;

namespace factorycapacityexchange.Models;

public partial class Machine
{
    public int MachineId { get; set; }

    public int FactoryId { get; set; }

    public string MachineCode { get; set; } = null!;

    public string MachineName { get; set; } = null!;

    public string? MachineType { get; set; }

    public decimal? Capacity { get; set; }

    public string? Manufacturer { get; set; }

    public int? InstallationYear { get; set; }

    public decimal? HealthScore { get; set; }

    public virtual Factory Factory { get; set; } = null!;

    public virtual ICollection<MachineAvailability> MachineAvailabilities { get; set; } = new List<MachineAvailability>();
}
