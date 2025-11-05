namespace EventManagementAPI.DTOs
{
    public class RegistrationDTO
    {
        public int Id { get; set; }
        public int EventId { get; set; }
        public int UserId { get; set; }
        public string UserName { get; set; } = string.Empty;
        public string UserEmail { get; set; } = string.Empty;
        public string? StudentId { get; set; }
        public string Status { get; set; } = string.Empty;
        public DateTime RegisteredAt { get; set; }
        public DateTime? CheckedInAt { get; set; }
        public EventDTO? Event { get; set; }
    }
}

