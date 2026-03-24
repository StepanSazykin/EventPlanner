namespace EventPlanner.Models.ViewModels
{
    public class EventRowViewModel
    {
        public int Id { get; set; }
        public string Title { get; set; } = string.Empty;
        public string StatusName { get; set; } = string.Empty;
        public string RoleName { get; set; } = string.Empty;
        public string? VenueName { get; set; }
        public DateOnly CreatedAt { get; set; }
    }
}
