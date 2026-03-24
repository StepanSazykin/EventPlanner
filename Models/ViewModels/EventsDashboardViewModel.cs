using EventPlanner.Controllers;
using Microsoft.AspNetCore.Mvc.Rendering;

namespace EventPlanner.Models.ViewModels
{
    public class EventsDashboardViewModel
    {
        public List<EventRowViewModel> Events { get; set; } = [];
        public int ActiveCount { get; set; }
        public int TotalTasks { get; set; }
        public int DoneTasks { get; set; }
        public DateOnly? NearestDate { get; set; }

        public List<SelectListItem> Categories { get; set; } = [];
    }
}
