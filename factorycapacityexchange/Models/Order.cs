using System;
using System.Collections.Generic;

namespace factorycapacityexchange.Models;

public partial class Order
{
    public int OrderId { get; set; }

    public int RequestId { get; set; }

    public int QuotationId { get; set; }

    public int CompanyId { get; set; }

    public int FactoryId { get; set; }

    public DateTime OrderDate { get; set; }

    public decimal TotalPrice { get; set; }

    public string CurrentStatus { get; set; } = null!;

    public DateOnly? DeliveryDate { get; set; }

    public virtual Company Company { get; set; } = null!;

    public virtual Factory Factory { get; set; } = null!;

    public virtual ICollection<Message> Messages { get; set; } = new List<Message>();

    public virtual ICollection<OrderStatusHistory> OrderStatusHistories { get; set; } = new List<OrderStatusHistory>();

    public virtual Quotation Quotation { get; set; } = null!;

    public virtual Rating? Rating { get; set; }

    public virtual ManufacturingRequest Request { get; set; } = null!;
}
