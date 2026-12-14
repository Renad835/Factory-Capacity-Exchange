namespace factorycapacityexchange.DTOs
{
    public class RequestFileDto
    {
        public int FileId { get; set; }

        public int RequestId { get; set; }

        public string FileName { get; set; } = null!;

        public string? FileType { get; set; }

        public DateTime UploadedAt { get; set; }
    }
}
