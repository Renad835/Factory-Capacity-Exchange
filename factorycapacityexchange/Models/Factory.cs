using System;
using System.Collections.Generic;

namespace factorycapacityexchange.Models;

public partial class Factory
{
    public int FactoryId { get; set; }

    public int UserId { get; set; }

    public string FactoryName { get; set; } = null!;

    public string? City { get; set; }

    public string? Address { get; set; }

    public string? Description { get; set; }

    public string VerificationStatus { get; set; } = null!;

    public decimal? OnTimeDeliveryRate { get; set; }

    public virtual ICollection<Machine> Machines { get; set; } = new List<Machine>();

    public virtual ICollection<Order> Orders { get; set; } = new List<Order>();

    public virtual ICollection<Quotation> Quotations { get; set; } = new List<Quotation>();

    public virtual ICollection<Rating> Ratings { get; set; } = new List<Rating>();

    public virtual User User { get; set; } = null!;

    public virtual ICollection<ManufacturingCategory> Categories { get; set; } = new List<ManufacturingCategory>();
}
