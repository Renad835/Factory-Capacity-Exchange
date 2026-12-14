using System;
using System.Collections.Generic;

namespace factorycapacityexchange.Models;

public partial class OrderStatusHistory
{
    public int StatusHistoryId { get; set; }

    public int OrderId { get; set; }

    public string Status { get; set; } = null!;

    public string? Notes { get; set; }

    public DateTime UpdatedAt { get; set; }

    public virtual Order Order { get; set; } = null!;
}
