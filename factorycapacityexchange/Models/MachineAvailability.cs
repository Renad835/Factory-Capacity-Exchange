using System;
using System.Collections.Generic;

namespace factorycapacityexchange.Models;

public partial class MachineAvailability
{
    public int AvailabilityId { get; set; }

    public int MachineId { get; set; }

    public DateOnly StartDate { get; set; }

    public DateOnly EndDate { get; set; }

    public decimal AvailableHours { get; set; }

    public decimal PricePerHour { get; set; }

    public virtual Machine Machine { get; set; } = null!;
}
