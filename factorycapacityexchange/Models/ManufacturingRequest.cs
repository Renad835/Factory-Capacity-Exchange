using System;
using System.Collections.Generic;

namespace factorycapacityexchange.Models;

public partial class ManufacturingRequest
{
    public int RequestId { get; set; }

    public int CompanyId { get; set; }

    public int CategoryId { get; set; }

    public string ProductName { get; set; } = null!;

    public string? Description { get; set; }

    public int Quantity { get; set; }

    public string? Material { get; set; }

    public DateOnly Deadline { get; set; }

    public string Status { get; set; } = null!;

    public DateTime CreatedAt { get; set; }

    public virtual ManufacturingCategory Category { get; set; } = null!;

    public virtual Company Company { get; set; } = null!;

    public virtual Order? Order { get; set; }

    public virtual ICollection<Quotation> Quotations { get; set; } = new List<Quotation>();

    public virtual ICollection<RequestFile> RequestFiles { get; set; } = new List<RequestFile>();
}
