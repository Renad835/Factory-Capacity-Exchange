using System;
using System.Collections.Generic;

namespace factorycapacityexchange.Models;

public partial class Company
{
    public int CompanyId { get; set; }

    public int UserId { get; set; }

    public string CompanyName { get; set; } = null!;

    public string? City { get; set; }

    public string? Address { get; set; }

    public string? Description { get; set; }

    public virtual ICollection<ManufacturingRequest> ManufacturingRequests { get; set; } = new List<ManufacturingRequest>();

    public virtual ICollection<Order> Orders { get; set; } = new List<Order>();

    public virtual ICollection<Rating> Ratings { get; set; } = new List<Rating>();

    public virtual User User { get; set; } = null!;
}
