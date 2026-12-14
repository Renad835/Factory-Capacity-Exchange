using System;
using System.Collections.Generic;

namespace factorycapacityexchange.Models;

public partial class MachineTypeCategory
{
    public string MachineType { get; set; } = null!;

    public int CategoryId { get; set; }

    public virtual ManufacturingCategory Category { get; set; } = null!;
}
