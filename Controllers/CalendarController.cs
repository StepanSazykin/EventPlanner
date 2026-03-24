// File: Controllers/CalendarController.cs
using EventPlanner.Data;
using EventPlanner.Models.ViewModels;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using System.Security.Claims;

namespace EventPlanner.Controllers;

[Authorize]
public class CalendarController(EventPlannerDbContext db) : Controller
{
    // GET /Calendar
    public async Task<IActionResult> Index(
        int? year, int? month, CancellationToken ct)
    {
        var today = DateTime.Today;
        var curYear = year ?? today.Year;
        var curMonth = month ?? today.Month;

        var userId = int.Parse(
            User.FindFirstValue(ClaimTypes.NameIdentifier)!);

        // Все финальные даты мероприятий пользователя в этом месяце
        var firstDay = new DateOnly(curYear, curMonth, 1);
        var lastDay = firstDay.AddMonths(1).AddDays(-1);

        // Мероприятия с финальной датой в этом месяце
        var finalEvents = await db.Events
            .Include(e => e.FinalDate)
            .Include(e => e.Status)
            .Where(e =>
                e.FinalDateId != null &&
                e.FinalDate!.ProposedDate1 >= firstDay &&
                e.FinalDate!.ProposedDate1 <= lastDay &&
                db.EventParticipants
                    .Any(ep => ep.EventId == e.Id && ep.UserId == userId))
            .Select(e => new CalendarEventVm
            {
                Id = e.Id,
                Title = e.Title,
                Date = e.FinalDate!.ProposedDate1,
                Time = e.FinalDate!.ProposedTime,
                StatusName = e.Status.Name
            })
            .ToListAsync(ct);

        // Мероприятия с лидирующей датой в этом месяце
        // (для тех у кого нет финальной даты)
        var eventsWithLeader = await db.Events
            .Include(e => e.Status)
            .Include(e => e.ProposedDates)
                .ThenInclude(pd => pd.DateVotes)
            .Where(e =>
                e.FinalDateId == null &&
                db.EventParticipants
                    .Any(ep => ep.EventId == e.Id && ep.UserId == userId) &&
                e.ProposedDates.Any(pd =>
                    pd.ProposedDate1 >= firstDay &&
                    pd.ProposedDate1 <= lastDay))
            .ToListAsync(ct);

        foreach (var ev in eventsWithLeader)
        {
            var maxVotes = ev.ProposedDates.Any()
                ? ev.ProposedDates.Max(pd => pd.DateVotes.Count) : 0;

            var leader = ev.ProposedDates
                .Where(pd =>
                    pd.DateVotes.Count == maxVotes &&
                    maxVotes > 0 &&
                    pd.ProposedDate1 >= firstDay &&
                    pd.ProposedDate1 <= lastDay)
                .OrderBy(pd => pd.ProposedDate1)
                .FirstOrDefault();

            if (leader is not null)
            {
                finalEvents.Add(new CalendarEventVm
                {
                    Id = ev.Id,
                    Title = ev.Title,
                    Date = leader.ProposedDate1,
                    Time = leader.ProposedTime,
                    StatusName = ev.Status.Name,
                    IsLeader = true
                });
            }
        }

        // Группируем по датам для сетки
        var eventsByDay = finalEvents
            .GroupBy(e => e.Date.Day)
            .ToDictionary(g => g.Key, g => g.ToList());

        // Дни для сетки календаря
        var daysInMonth = DateTime.DaysInMonth(curYear, curMonth);
        var startDayOfWeek = (int)new DateTime(curYear, curMonth, 1).DayOfWeek;
        startDayOfWeek = startDayOfWeek == 0 ? 7 : startDayOfWeek; // Пн=1

        var vm = new CalendarViewModel
        {
            Year = curYear,
            Month = curMonth,
            DaysInMonth = daysInMonth,
            StartDayOfWeek = startDayOfWeek,
            Today = DateOnly.FromDateTime(today),
            EventsByDay = eventsByDay,
            AllEvents = finalEvents
                .OrderBy(e => e.Date)
                .ThenBy(e => e.Time)
                .ToList()
        };

        return View(vm);
    }
}