using System;
using System.Collections.Generic;

namespace factorycapacityexchange.Models;

public partial class ManufacturingCategory
{
    public int CategoryId { get; set; }

    public string CategoryName { get; set; } = null!;

    public string? Description { get; set; }

    public virtual ICollection<MachineTypeCategory> MachineTypeCategories { get; set; } = new List<MachineTypeCategory>();

    public virtual ICollection<ManufacturingRequest> ManufacturingRequests { get; set; } = new List<ManufacturingRequest>();

    public virtual ICollection<Factory> Factories { get; set; } = new List<Factory>();
}
