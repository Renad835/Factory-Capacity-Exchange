using System.ComponentModel.DataAnnotations;

namespace FactoryCapacityExchange.MVC.ViewModels;

public sealed class MessageItemViewModel { public int MessageId { get; set; } public int OrderId { get; set; } public int SenderId { get; set; } public int ReceiverId { get; set; } public string Content { get; set; }=string.Empty; public DateTime SentAt { get; set; } public bool IsRead { get; set; } public string SenderLabel { get; set; }=string.Empty; }
public sealed class MessagesIndexViewModel { public List<OrderViewModel> Orders { get; set; }=new(); public string? Message { get; set; } public bool Unavailable { get; set; } }
public sealed class OrderConversationViewModel { public OrderViewModel Order { get; set; }=new(); public List<MessageItemViewModel> Messages { get; set; }=new(); public bool CanSend { get; set; } public string? Message { get; set; } }
public sealed class SendMessageViewModel : IValidatableObject { [Required, StringLength(2000)] public string Content { get; set; }=string.Empty; public IEnumerable<ValidationResult> Validate(ValidationContext context) { if(string.IsNullOrWhiteSpace(Content)) yield return new ValidationResult("Message cannot be empty or whitespace.",[nameof(Content)]); } }
public sealed class NotificationItemViewModel { public FactoryNotificationViewModel Notification { get; set; }=new(); public string? Link { get; set; } public string? LinkLabel { get; set; } }
public sealed class NotificationsPageViewModel { public List<NotificationItemViewModel> Items { get; set; }=new(); public string? Message { get; set; } }
public sealed class RequestFilesPageViewModel { public ManufacturingRequestViewModel Request { get; set; }=new(); public List<RequestFileViewModel> Files { get; set; }=new(); public bool CanUpload { get; set; } public bool CanDelete { get; set; } public string? Message { get; set; } }
public sealed class RequestFileViewModel { public int FileId { get; set; } public int RequestId { get; set; } public string FileName { get; set; }=string.Empty; public string? FileType { get; set; } public DateTime UploadedAt { get; set; } }
public sealed class RatingViewModel { public int RatingId { get; set; } public int OrderId { get; set; } public int CompanyId { get; set; } public string CompanyName { get; set; }=string.Empty; public int FactoryId { get; set; } public string FactoryName { get; set; }=string.Empty; public int Score { get; set; } public string? Review { get; set; } public DateTime CreatedAt { get; set; } }
public sealed class RatingsPageViewModel { public List<RatingViewModel> Ratings { get; set; }=new(); public string? Message { get; set; } }
public sealed class RatingDetailsViewModel { public RatingViewModel Rating { get; set; }=new(); }
public sealed class CreateRatingViewModel { [Range(1,5,ErrorMessage="Choose a score from 1 to 5.")] public int Score { get; set; } [StringLength(500,ErrorMessage="Review cannot exceed 500 characters.")] public string? Review { get; set; } public OrderViewModel Order { get; set; }=new(); public bool AlreadyRated { get; set; } public string? Message { get; set; } }
