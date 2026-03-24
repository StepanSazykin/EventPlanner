namespace EventPlanner.Models.ViewModels
{
    public class CalendarViewModel
    {
        public int Year { get; set; }
        public int Month { get; set; }
        public int DaysInMonth { get; set; }
        public int StartDayOfWeek { get; set; }
        public DateOnly Today { get; set; }

        public Dictionary<int, List<CalendarEventVm>> EventsByDay { get; set; } = [];
        public List<CalendarEventVm> AllEvents { get; set; } = [];

        public string MonthName => new System.Globalization.CultureInfo("ru-RU")
            .DateTimeFormat.GetMonthName(Month);
    }

    public class CalendarEventVm
    {
        public int Id { get; set; }
        public string Title { get; set; } = string.Empty;
        public DateOnly Date { get; set; }
        public TimeOnly? Time { get; set; }
        public string StatusName { get; set; } = string.Empty;
        public bool IsLeader { get; set; } // лидирующая дата (не финальная)
    }
}
