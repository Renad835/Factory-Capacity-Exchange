using System;
using System.Collections.Generic;

namespace factorycapacityexchange.Models;

public partial class Rating
{
    public int RatingId { get; set; }

    public int OrderId { get; set; }

    public int CompanyId { get; set; }

    public int FactoryId { get; set; }

    public int Score { get; set; }

    public string? Review { get; set; }

    public DateTime CreatedAt { get; set; }

    public virtual Company Company { get; set; } = null!;

    public virtual Factory Factory { get; set; } = null!;

    public virtual Order Order { get; set; } = null!;
}
