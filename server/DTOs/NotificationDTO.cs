namespace EventManagementAPI.DTOs
{
    public class NotificationDTO
    {
        public int Id { get; set; }
        public string Message { get; set; } = string.Empty;
        public string? Title { get; set; }
        public int? EventId { get; set; }
        public DateTime CreatedAt { get; set; }
        public bool IsRead { get; set; }
    }
}

