namespace FactoryCapacityExchange.MVC.ViewModels;

public sealed class AdminUserViewModel { public int UserId { get; set; } public string Name { get; set; }=string.Empty; public string Email { get; set; }=string.Empty; public string? Phone { get; set; } public string Role { get; set; }=string.Empty; public DateTime CreatedAt { get; set; } }
public sealed class AdminDashboardViewModel
{
    public List<AdminUserViewModel> Users { get; set; }=new(); public List<CompanyDto> Companies { get; set; }=new(); public List<FactoryDto> Factories { get; set; }=new(); public List<ManufacturingRequestDto> Requests { get; set; }=new(); public List<QuotationViewModel> Quotations { get; set; }=new(); public List<OrderViewModel> Orders { get; set; }=new();
    public bool UsersUnavailable { get; set; } public bool CompaniesUnavailable { get; set; } public bool FactoriesUnavailable { get; set; } public bool RequestsUnavailable { get; set; } public bool QuotationsUnavailable { get; set; } public bool OrdersUnavailable { get; set; }
}
public sealed class AdminFactoryListViewModel { public List<FactoryDto> Factories { get; set; }=new(); public string? Message { get; set; } }
public sealed class AdminFactoryDetailsViewModel { public FactoryDto Factory { get; set; }=new(); public string? Message { get; set; } }
public sealed class AdminUserListViewModel { public List<AdminUserViewModel> Users { get; set; }=new(); public string? Message { get; set; } }
public sealed class AdminUserDetailsViewModel { public AdminUserViewModel User { get; set; }=new(); public bool IsCurrentAdmin { get; set; } public string? Message { get; set; } }
public sealed class AdminRequestDetailsViewModel { public ManufacturingRequestDto Request { get; set; }=new(); }
public sealed class AdminQuotationDetailsViewModel { public QuotationViewModel Quotation { get; set; }=new(); }
public sealed class AdminOrderDetailsViewModel { public OrderViewModel Order { get; set; }=new(); public List<OrderStatusHistoryViewModel> History { get; set; }=new(); public bool HistoryUnavailable { get; set; } }
public sealed class AdminListPageViewModel<T> { public List<T> Items { get; set; }=new(); public string? Message { get; set; } }
