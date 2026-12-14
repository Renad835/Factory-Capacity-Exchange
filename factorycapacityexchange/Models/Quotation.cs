using System;
using System.Collections.Generic;

namespace factorycapacityexchange.Models;

public partial class Quotation
{
    public int QuotationId { get; set; }

    public int RequestId { get; set; }

    public int FactoryId { get; set; }

    public decimal Price { get; set; }

    public int DeliveryDays { get; set; }

    public string? Notes { get; set; }

    public string Status { get; set; } = null!;

    public DateTime CreatedAt { get; set; }

    public virtual Factory Factory { get; set; } = null!;

    public virtual Order? Order { get; set; }

    public virtual ManufacturingRequest Request { get; set; } = null!;
}
