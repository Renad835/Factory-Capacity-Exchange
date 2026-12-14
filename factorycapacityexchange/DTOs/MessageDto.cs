namespace factorycapacityexchange.DTOs
{
    public class MessageDto
    {
        public int MessageId { get; set; }

        public int OrderId { get; set; }

        public int SenderId { get; set; }

        public int ReceiverId { get; set; }

        public string Content { get; set; } = null!;

        public DateTime SentAt { get; set; }

        public bool IsRead { get; set; }
    }
}
