namespace EventManagementAPI.DTOs
{
    public class EventDTO
    {
        public int Id { get; set; }
        public string Title { get; set; } = string.Empty;
        public string Description { get; set; } = string.Empty;
        public string? BannerUrl { get; set; }
        public string Venue { get; set; } = string.Empty;
        public DateTime EventDateTime { get; set; }
        public string Department { get; set; } = string.Empty;
        public string Category { get; set; } = string.Empty;
        public int? ParticipantLimit { get; set; }
        public DateTime RegistrationDeadline { get; set; }
        public string Status { get; set; } = string.Empty;
        public string? Rules { get; set; }
        public int OrganizerId { get; set; }
        public string OrganizerName { get; set; } = string.Empty;
        public DateTime CreatedAt { get; set; }
        public int RegistrationCount { get; set; }
        public bool IsRegistered { get; set; }
    }

    public class CreateEventDTO
    {
        public string Title { get; set; } = string.Empty;
        public string Description { get; set; } = string.Empty;
        public string? BannerUrl { get; set; }
        public string Venue { get; set; } = string.Empty;
        public DateTime EventDateTime { get; set; }
        public string Department { get; set; } = string.Empty;
        public string Category { get; set; } = string.Empty;
        public int? ParticipantLimit { get; set; }
        public DateTime RegistrationDeadline { get; set; }
        public string? Rules { get; set; }
    }

    public class UpdateEventDTO
    {
        public string? Title { get; set; }
        public string? Description { get; set; }
        public string? BannerUrl { get; set; }
        public string? Venue { get; set; }
        public DateTime? EventDateTime { get; set; }
        public string? Department { get; set; }
        public string? Category { get; set; }
        public int? ParticipantLimit { get; set; }
        public DateTime? RegistrationDeadline { get; set; }
        public string? Status { get; set; }
        public string? Rules { get; set; }
    }
}

