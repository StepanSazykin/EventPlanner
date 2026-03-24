// File: Controllers/EventsController.cs
using EventPlanner.Data;
using EventPlanner.Models.Generated;
using EventPlanner.Models.ViewModels;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.Rendering;
using Microsoft.EntityFrameworkCore;
using System.Security.Claims;
using Task = EventPlanner.Models.Generated.Task;

namespace EventPlanner.Controllers;

[Authorize]
public class EventsController(EventPlannerDbContext db) : Controller
{
    // GET /Events
    public async Task<IActionResult> Index(CancellationToken ct)
    {
        var userId = int.Parse(User.FindFirstValue(ClaimTypes.NameIdentifier)!);

        // Все мероприятия, где пользователь — участник или организатор
        var events = await db.EventParticipants
            .Where(ep => ep.UserId == userId)
            .Include(ep => ep.Event)
                .ThenInclude(e => e.Status)
            .Include(ep => ep.Event)
                .ThenInclude(e => e.Venue)
            .Include(ep => ep.Role)
            .Select(ep => new EventRowViewModel
            {
                Id = ep.Event.Id,
                Title = ep.Event.Title,
                StatusName = ep.Event.Status.Name,
                RoleName = ep.Role.Name,
                VenueName = ep.Event.Venue != null ? ep.Event.Venue.Name : null,
                CreatedAt = ep.Event.CreatedAt
            })
            .OrderByDescending(e => e.CreatedAt)
            .ToListAsync(ct);

        // Статистика для карточек
        var activeCount = events.Count(e => e.StatusName == "Активное");

        var totalTasks = await db.Tasks
            .Where(t => db.EventParticipants
                .Any(ep => ep.UserId == userId && ep.EventId == t.EventId))
            .CountAsync(ct);

        var doneTasks = await db.Tasks
            .Where(t => t.Status.Name == "Выполнена" &&
                        db.EventParticipants
                            .Any(ep => ep.UserId == userId && ep.EventId == t.EventId))
            .CountAsync(ct);

        // Ближайшее мероприятие (по дате голосования)
        var nearest = await db.ProposedDates
            .Where(pd =>
                pd.ProposedDate1 >= DateOnly.FromDateTime(DateTime.Today) &&
                db.EventParticipants
                    .Any(ep => ep.UserId == userId && ep.EventId == pd.EventId))
            .OrderBy(pd => pd.ProposedDate1)
            .Select(pd => pd.ProposedDate1)
            .FirstOrDefaultAsync(ct);

        var vm = new EventsDashboardViewModel
        {
            Events = events,
            ActiveCount = activeCount,
            TotalTasks = totalTasks,
            DoneTasks = doneTasks,
            NearestDate = nearest == default ? null : nearest
        };

        vm.Categories = await GetCategoriesAsync(ct);
        return View(vm);
    }

    // GET /Events/Create
    [HttpGet]
    public async Task<IActionResult> Create(CancellationToken ct)
    {
        var vm = new CreateEventViewModel
        {
            Categories = await GetCategoriesAsync(ct)
        };
        return View(vm);
    }

    // POST /Events/Create
    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Create(
        CreateEventViewModel model,
        CancellationToken ct)
    {
        if (!ModelState.IsValid)
        {
            model.Categories = await GetCategoriesAsync(ct);
            return View(model);
        }

        var userId = int.Parse(User.FindFirstValue(ClaimTypes.NameIdentifier)!);

        // Статус "Активное" — ID=1 по нашим seed-данным
        var activeStatus = await db.EventStatuses
            .FirstAsync(s => s.Name == "Активное", ct);

        // Организатор роль
        var organizerRole = await db.ParticipantRoles
            .FirstAsync(r => r.Name == "Организатор", ct);

        // Место проведения — найти или создать
        Venue? venue = null;
        if (!string.IsNullOrWhiteSpace(model.VenueName))
        {
            var venueName = model.VenueName.Trim();
            venue = await db.Venues
                .FirstOrDefaultAsync(v => v.Name == venueName, ct);

            if (venue is null)
            {
                venue = new Venue { Name = venueName };
                db.Venues.Add(venue);
                await db.SaveChangesAsync(ct);
            }
        }

        // Создаём мероприятие
        var ev = new Event
        {
            Title = model.Title.Trim(),
            Description = model.Description?.Trim(),
            Goal = model.Goal?.Trim(),
            OrganizerId = userId,
            StatusId = activeStatus.Id,
            CategoryId = model.CategoryId,
            VenueId = venue?.Id,
            CreatedAt = DateOnly.FromDateTime(DateTime.Today)
        };

        db.Events.Add(ev);
        await db.SaveChangesAsync(ct);

        // Добавляем организатора как участника
        var participant = new EventParticipant
        {
            EventId = ev.Id,
            UserId = userId,
            RoleId = organizerRole.Id,
            AddedAt = DateOnly.FromDateTime(DateTime.Today)
        };

        db.EventParticipants.Add(participant);
        await db.SaveChangesAsync(ct);

        return RedirectToAction("Details", new { id = ev.Id });
    }

    // ── Приватный хелпер: список категорий ───────────────────
    private async Task<List<SelectListItem>> GetCategoriesAsync(
        CancellationToken ct)
    {
        return await db.EventCategories
            .OrderBy(c => c.Name == "Другое" ? 1 : 0)
            .ThenBy(c => c.Name)
            .Select(c => new SelectListItem
            {
                Value = c.Id.ToString(),
                Text = c.Name
            })
            .ToListAsync(ct);
    }

    // GET /Events/Details/5
    [HttpGet]
    public async Task<IActionResult> Details(
    int id, string tab = "participants", CancellationToken ct = default)
    {
        var userId = int.Parse(User.FindFirstValue(ClaimTypes.NameIdentifier)!);

        var isParticipant = await db.EventParticipants
            .AnyAsync(ep => ep.EventId == id && ep.UserId == userId, ct);
        if (!isParticipant) return RedirectToAction("Index");

        var ev = await db.Events
            .Include(e => e.Status)
            .Include(e => e.Venue)
            .Include(e => e.Category)
            .Include(e => e.Organizer)
            .Include(e => e.FinalDate)
            .Include(e => e.EventParticipants)
                .ThenInclude(ep => ep.User)
            .Include(e => e.EventParticipants)
                .ThenInclude(ep => ep.Role)
            .Include(e => e.ProposedDates)
                .ThenInclude(pd => pd.ProposedBy)
            .Include(e => e.ProposedDates)
                .ThenInclude(pd => pd.DateVotes)
                    .ThenInclude(dv => dv.User)
            .Include(e => e.Tasks)
                .ThenInclude(t => t.Assignee)
            .Include(e => e.Tasks)
                .ThenInclude(t => t.Status)
            .Include(e => e.Tasks)
                .ThenInclude(t => t.CreatedBy)
            .FirstOrDefaultAsync(e => e.Id == id, ct);

        if (ev is null) return RedirectToAction("Index");

        var isOrganizer = ev.OrganizerId == userId;
        var culture = new System.Globalization.CultureInfo("ru-RU");

        // ── Участники ──────────────────────────────────────────
        var participants = ev.EventParticipants.Select(ep => new ParticipantRowVm
        {
            UserId = ep.UserId,
            Login = ep.User.Login,
            RoleName = ep.Role.Name,
            AddedAt = ep.AddedAt.ToString("dd.MM.yyyy")
        }).ToList();

        // ── Даты ───────────────────────────────────────────────
        var maxVotes = ev.ProposedDates.Any()
            ? ev.ProposedDates.Max(pd => pd.DateVotes.Count) : 0;

        var dates = ev.ProposedDates
            .OrderByDescending(pd => pd.DateVotes.Count)
            .ThenBy(pd => pd.ProposedDate1)
            .Select(pd => new ProposedDateVm
            {
                Id = pd.Id,
                Date = pd.ProposedDate1,
                Time = pd.ProposedTime,
                VoteCount = pd.DateVotes.Count,
                IsLeader = pd.DateVotes.Count == maxVotes && maxVotes > 0,
                UserVoted = pd.DateVotes.Any(dv => dv.UserId == userId),
                ProposedByLogin = pd.ProposedBy?.Login,
                IsFinal = ev.FinalDateId == pd.Id,
                VoteDetails = pd.DateVotes
                    .OrderBy(dv => dv.VotedAt)
                    .Select(dv => new VoteDetailVm
                    {
                        Login = dv.User.Login,
                        VotedAt = dv.VotedAt,
                        ChangedCount = dv.ChangedCount
                    }).ToList()
            }).ToList();

        bool userHasVoted = dates.Any(d => d.UserVoted);
        int participantCnt = participants.Count;
        int votedCnt = ev.ProposedDates
            .SelectMany(pd => pd.DateVotes)
            .Select(dv => dv.UserId)
            .Distinct().Count();
        bool allVoted = participantCnt > 0 && votedCnt >= participantCnt;

        // Итоговая дата
        string? finalDateStr = null;
        if (ev.FinalDate is not null)
        {
            finalDateStr = ev.FinalDate.ProposedDate1
                .ToString("d MMMM yyyy", culture);
            if (ev.FinalDate.ProposedTime.HasValue)
                finalDateStr += $" в {ev.FinalDate.ProposedTime.Value:HH:mm}";
        }

        // ── Задачи ─────────────────────────────────────────────
        var tasks = ev.Tasks
            .OrderBy(t => t.Status.Name == "Выполнена" ? 1 : 0)
            .ThenBy(t => t.CreatedAt)
            .Select(t =>
            {
                bool isDone = t.Status.Name == "Выполнена";
                bool isAssignee = t.AssigneeId == userId;
                bool isCreator = t.CreatedById == userId;
                bool canComplete = !isDone && (isAssignee || isOrganizer);
                bool canDelete = !isDone && (isCreator || isOrganizer);
                bool canAssign = !isDone && t.AssigneeId == null &&
                                    (isCreator || isOrganizer);

                return new TaskRowVm
                {
                    Id = t.Id,
                    Description = t.Description,
                    AssigneeId = t.AssigneeId,
                    AssigneeName = t.Assignee?.Login,
                    CreatedById = t.CreatedById,
                    IsDone = isDone,
                    CanComplete = canComplete,
                    CanDelete = canDelete,
                    CanAssign = canAssign
                };
            }).ToList();

        // Опции для назначения задач
        // Организатор — все участники
        // Участник — только себя и организатора
        var assignableOptions = isOrganizer
            ? ev.EventParticipants
                .Select(ep => new SelectListItem
                {
                    Value = ep.UserId.ToString(),
                    Text = ep.User.Login
                }).ToList()
            : ev.EventParticipants
                .Where(ep => ep.UserId == userId ||
                             ep.UserId == ev.OrganizerId)
                .Select(ep => new SelectListItem
                {
                    Value = ep.UserId.ToString(),
                    Text = ep.User.Login
                }).ToList();

        var vm = new EventDetailsViewModel
        {
            Id = ev.Id,
            Title = ev.Title,
            Description = ev.Description,
            Goal = ev.Goal,
            VenueName = ev.Venue?.Name,
            StatusName = ev.Status.Name,
            IsOrganizer = isOrganizer,
            ActiveTab = tab,
            FinalDateId = ev.FinalDateId,
            FinalDateStr = finalDateStr,
            Participants = participants,
            ProposedDates = dates,
            UserHasVoted = userHasVoted,
            AllVoted = allVoted,
            Tasks = tasks,
            ParticipantOptions = ev.EventParticipants
                .Select(ep => new SelectListItem
                {
                    Value = ep.UserId.ToString(),
                    Text = ep.User.Login
                }).ToList(),
            AssignableOptions = assignableOptions,
            CurrentUserId = userId
        };

        return View(vm);
    }

    // ── УЧАСТНИКИ ────────────────────────────────────────────────────

    // POST /Events/AddParticipant
    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> AddParticipant(
        int eventId, string loginOrEmail, CancellationToken ct)
    {
        var userId = int.Parse(User.FindFirstValue(ClaimTypes.NameIdentifier)!);
        if (!await IsOrganizerAsync(eventId, userId, ct))
            return Forbid();

        var target = await db.Users.FirstOrDefaultAsync(
            u => u.Login == loginOrEmail || u.Email == loginOrEmail, ct);

        if (target is null)
        {
            TempData["Error"] = "Пользователь не найден";
            return RedirectToAction("Details", new { id = eventId, tab = "participants" });
        }

        bool already = await db.EventParticipants
            .AnyAsync(ep => ep.EventId == eventId && ep.UserId == target.Id, ct);

        if (already)
        {
            TempData["Error"] = "Пользователь уже является участником";
            return RedirectToAction("Details", new { id = eventId, tab = "participants" });
        }

        var participantRole = await db.ParticipantRoles
            .FirstAsync(r => r.Name == "Участник", ct);

        db.EventParticipants.Add(new EventParticipant
        {
            EventId = eventId,
            UserId = target.Id,
            RoleId = participantRole.Id,
            AddedAt = DateOnly.FromDateTime(DateTime.Today)
        });
        await db.SaveChangesAsync(ct);

        return RedirectToAction("Details", new { id = eventId, tab = "participants" });
    }

    // POST /Events/RemoveParticipant
    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> RemoveParticipant(
        int eventId, int participantUserId, CancellationToken ct)
    {
        var userId = int.Parse(User.FindFirstValue(ClaimTypes.NameIdentifier)!);
        if (!await IsOrganizerAsync(eventId, userId, ct))
            return Forbid();

        var ep = await db.EventParticipants.FirstOrDefaultAsync(
            ep => ep.EventId == eventId && ep.UserId == participantUserId, ct);

        if (ep is not null)
        {
            db.EventParticipants.Remove(ep);
            await db.SaveChangesAsync(ct);
        }

        return RedirectToAction("Details", new { id = eventId, tab = "participants" });
    }

    // ── ДАТЫ ─────────────────────────────────────────────────────────

    // POST /Events/ProposeDate
    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> ProposeDate(
    int eventId, DateOnly proposedDate,
    TimeOnly? proposedTime, CancellationToken ct)
    {
        var userId = int.Parse(User.FindFirstValue(ClaimTypes.NameIdentifier)!);
        var isParticipant = await db.EventParticipants
            .AnyAsync(ep => ep.EventId == eventId && ep.UserId == userId, ct);
        if (!isParticipant) return Forbid();

        bool exists = await db.ProposedDates.AnyAsync(
            pd => pd.EventId == eventId &&
                  pd.ProposedDate1 == proposedDate, ct);

        if (!exists)
        {
            db.ProposedDates.Add(new ProposedDate
            {
                EventId = eventId,
                ProposedDate1 = proposedDate,
                ProposedTime = proposedTime,
                ProposedById = userId
            });
            await db.SaveChangesAsync(ct);
        }
        else
        {
            TempData["Error"] = "Такая дата уже предложена";
        }

        return RedirectToAction("Details", new { id = eventId, tab = "dates" });
    }

    // POST /Events/VoteDate
    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> VoteDate(
    int eventId, int[]? selectedDateIds, CancellationToken ct)
    {
        var userId = int.Parse(User.FindFirstValue(ClaimTypes.NameIdentifier)!);
        var isParticipant = await db.EventParticipants
            .AnyAsync(ep => ep.EventId == eventId && ep.UserId == userId, ct);
        if (!isParticipant) return Forbid();

        var allDates = await db.ProposedDates
            .Include(pd => pd.DateVotes)
            .Where(pd => pd.EventId == eventId)
            .ToListAsync(ct);

        var now = DateTime.Now;

        // Для каждой даты — обновляем голос
        foreach (var date in allDates)
        {
            var existingVote = date.DateVotes
                .FirstOrDefault(dv => dv.UserId == userId);

            bool wantsToVote = selectedDateIds?.Contains(date.Id) == true;

            if (wantsToVote && existingVote is null)
            {
                // Новый голос
                date.DateVotes.Add(new DateVote
                {
                    DateId = date.Id,
                    UserId = userId,
                    VotedAt = now,
                    ChangedCount = 0
                });
            }
            else if (!wantsToVote && existingVote is not null)
            {
                // Снимаем голос
                date.DateVotes.Remove(existingVote);
            }
            else if (wantsToVote && existingVote is not null)
            {
                // Переголосование — увеличиваем счётчик
                existingVote.ChangedCount++;
                existingVote.VotedAt = now;
            }
        }

        await db.SaveChangesAsync(ct);
        return RedirectToAction("Details", new { id = eventId, tab = "dates" });
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> SetFinalDate(
    int eventId, int dateId, CancellationToken ct)
    {
        var userId = int.Parse(User.FindFirstValue(ClaimTypes.NameIdentifier)!);
        if (!await IsOrganizerAsync(eventId, userId, ct))
            return Forbid();

        var ev = await db.Events.FindAsync([eventId], ct);
        if (ev is null) return NotFound();

        var date = await db.ProposedDates
            .FirstOrDefaultAsync(pd => pd.Id == dateId && pd.EventId == eventId, ct);
        if (date is null) return NotFound();

        ev.FinalDateId = dateId;
        await db.SaveChangesAsync(ct);

        TempData["Success"] = "Итоговая дата установлена";
        return RedirectToAction("Details", new { id = eventId, tab = "dates" });
    }

    // ── ЗАДАЧИ ───────────────────────────────────────────────────────

    // POST /Events/AddTask
    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> AddTask(
    int eventId, string description,
    int? assigneeId, CancellationToken ct)
    {
        var userId = int.Parse(User.FindFirstValue(ClaimTypes.NameIdentifier)!);
        var isParticipant = await db.EventParticipants
            .AnyAsync(ep => ep.EventId == eventId && ep.UserId == userId, ct);
        if (!isParticipant) return Forbid();

        var isOrganizer = await IsOrganizerAsync(eventId, userId, ct);

        // Участник может назначить только себя или организатора
        if (!isOrganizer && assigneeId.HasValue)
        {
            var ev2 = await db.Events.FindAsync([eventId], ct);
            if (assigneeId != userId && assigneeId != ev2?.OrganizerId)
                assigneeId = userId; // сброс до себя
        }

        if (string.IsNullOrWhiteSpace(description))
            return RedirectToAction("Details", new { id = eventId, tab = "tasks" });

        var notDoneStatus = await db.TaskStatuses
            .FirstAsync(s => s.Name == "Не выполнена", ct);

        db.Tasks.Add(new Task
        {
            EventId = eventId,
            Description = description.Trim(),
            AssigneeId = assigneeId,
            StatusId = notDoneStatus.Id,
            CreatedAt = DateOnly.FromDateTime(DateTime.Today),
            CreatedById = userId
        });
        await db.SaveChangesAsync(ct);

        return RedirectToAction("Details", new { id = eventId, tab = "tasks" });
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> AssignTask(
    int eventId, int taskId, int assigneeId, CancellationToken ct)
    {
        var userId = int.Parse(User.FindFirstValue(ClaimTypes.NameIdentifier)!);
        var isOrganizer = await IsOrganizerAsync(eventId, userId, ct);

        var task = await db.Tasks
            .FirstOrDefaultAsync(t => t.Id == taskId && t.EventId == eventId, ct);

        if (task is null || task.AssigneeId is not null)
            return RedirectToAction("Details", new { id = eventId, tab = "tasks" });

        // Участник может назначить только себя или организатора
        if (!isOrganizer)
        {
            var ev2 = await db.Events.FindAsync([eventId], ct);
            if (assigneeId != userId && assigneeId != ev2?.OrganizerId)
                return Forbid();
        }

        task.AssigneeId = assigneeId;
        await db.SaveChangesAsync(ct);

        return RedirectToAction("Details", new { id = eventId, tab = "tasks" });
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> TakeTask(
    int eventId, int taskId, CancellationToken ct)
    {
        var userId = int.Parse(User.FindFirstValue(ClaimTypes.NameIdentifier)!);
        var isParticipant = await db.EventParticipants
            .AnyAsync(ep => ep.EventId == eventId && ep.UserId == userId, ct);
        if (!isParticipant) return Forbid();

        var task = await db.Tasks
            .FirstOrDefaultAsync(t => t.Id == taskId &&
                                      t.EventId == eventId &&
                                      t.AssigneeId == null, ct);

        if (task is not null)
        {
            task.AssigneeId = userId;
            await db.SaveChangesAsync(ct);
        }

        return RedirectToAction("Details", new { id = eventId, tab = "tasks" });
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> LeaveTask(
    int eventId, int taskId, CancellationToken ct)
    {
        var userId = int.Parse(User.FindFirstValue(ClaimTypes.NameIdentifier)!);

        var task = await db.Tasks
            .FirstOrDefaultAsync(t => t.Id == taskId &&
                                      t.EventId == eventId &&
                                      t.AssigneeId == userId, ct);

        if (task is not null)
        {
            task.AssigneeId = null;
            await db.SaveChangesAsync(ct);
        }

        return RedirectToAction("Details", new { id = eventId, tab = "tasks" });
    }


    // POST /Events/ToggleTask
    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> CompleteTask(
    int eventId, int taskId, CancellationToken ct)
    {
        var userId = int.Parse(User.FindFirstValue(ClaimTypes.NameIdentifier)!);
        var isOrganizer = await IsOrganizerAsync(eventId, userId, ct);

        var task = await db.Tasks
            .Include(t => t.Status)
            .FirstOrDefaultAsync(t => t.Id == taskId && t.EventId == eventId, ct);

        if (task is null) return NotFound();
        if (task.Status.Name == "Выполнена")
            return RedirectToAction("Details", new { id = eventId, tab = "tasks" });

        // Завершить может только ответственный или организатор
        if (!isOrganizer && task.AssigneeId != userId)
            return Forbid();

        var doneStatus = await db.TaskStatuses
            .FirstAsync(s => s.Name == "Выполнена", ct);

        task.StatusId = doneStatus.Id;
        await db.SaveChangesAsync(ct);

        return RedirectToAction("Details", new { id = eventId, tab = "tasks" });
    }

    // POST /Events/DeleteTask
    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> DeleteTask(
        int eventId, int taskId, CancellationToken ct)
    {
        var userId = int.Parse(User.FindFirstValue(ClaimTypes.NameIdentifier)!);
        if (!await IsOrganizerAsync(eventId, userId, ct))
            return Forbid();

        var task = await db.Tasks
            .FirstOrDefaultAsync(t => t.Id == taskId && t.EventId == eventId, ct);

        if (task is not null)
        {
            db.Tasks.Remove(task);
            await db.SaveChangesAsync(ct);
        }

        return RedirectToAction("Details", new { id = eventId, tab = "tasks" });
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> SetStatus(
    int id, string statusName, CancellationToken ct)
    {
        var userId = int.Parse(User.FindFirstValue(ClaimTypes.NameIdentifier)!);
        if (!await IsOrganizerAsync(id, userId, ct))
            return Forbid();

        var ev = await db.Events.FindAsync([id], ct);
        if (ev is null) return NotFound();

        var status = await db.EventStatuses
            .FirstOrDefaultAsync(s => s.Name == statusName, ct);
        if (status is null) return NotFound();

        ev.StatusId = status.Id;
        await db.SaveChangesAsync(ct);

        return RedirectToAction("Details", new { id });
    }

    // GET /Events/SearchUsers?query=xxx&eventId=1
    // AJAX-поиск пользователей для добавления участников
    [HttpGet]
    public async Task<IActionResult> SearchUsers(
        string query, int eventId, CancellationToken ct)
    {
        if (string.IsNullOrWhiteSpace(query) || query.Length < 2)
            return Json(new List<object>());

        // Уже участники этого события
        var existingIds = await db.EventParticipants
            .Where(ep => ep.EventId == eventId)
            .Select(ep => ep.UserId)
            .ToListAsync(ct);

        var users = await db.Users
            .Where(u =>
                !existingIds.Contains(u.Id) &&
                (u.IsPublic ||
                 u.Login == query ||
                 u.Email == query) &&
                (u.Login.Contains(query) || u.Email.Contains(query)))
            .OrderBy(u => u.Login)
            .Take(10)
            .Select(u => new { u.Id, u.Login, u.Email, u.IsPublic })
            .ToListAsync(ct);

        return Json(users);
    }

    // POST /Events/RemoveProposedDate
    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> RemoveProposedDate(
        int eventId, int dateId, CancellationToken ct)
    {
        var userId = int.Parse(User.FindFirstValue(ClaimTypes.NameIdentifier)!);

        // Удалить может организатор
        var isOrganizer = await IsOrganizerAsync(eventId, userId, ct);
        if (!isOrganizer) return Forbid();

        var date = await db.ProposedDates
            .FirstOrDefaultAsync(pd => pd.Id == dateId && pd.EventId == eventId, ct);

        if (date is not null)
        {
            db.ProposedDates.Remove(date);
            await db.SaveChangesAsync(ct);
        }

        return RedirectToAction("Details", new { id = eventId, tab = "dates" });
    }

    // GET /Events/Edit/5
    [HttpGet]
    public async Task<IActionResult> Edit(int id, CancellationToken ct)
    {
        var userId = int.Parse(User.FindFirstValue(ClaimTypes.NameIdentifier)!);
        if (!await IsOrganizerAsync(id, userId, ct))
            return RedirectToAction("Index");

        var ev = await db.Events
            .Include(e => e.Venue)
            .FirstOrDefaultAsync(e => e.Id == id, ct);

        if (ev is null) return RedirectToAction("Index");

        var vm = new EditEventViewModel
        {
            Id = ev.Id,
            Title = ev.Title,
            Description = ev.Description,
            Goal = ev.Goal,
            CategoryId = ev.CategoryId,
            VenueName = ev.Venue?.Name,
            Categories = await GetCategoriesAsync(ct)
        };

        return View(vm);
    }

    // POST /Events/Edit/5
    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Edit(
        EditEventViewModel model, CancellationToken ct)
    {
        var userId = int.Parse(User.FindFirstValue(ClaimTypes.NameIdentifier)!);
        if (!await IsOrganizerAsync(model.Id, userId, ct))
            return RedirectToAction("Index");

        if (!ModelState.IsValid)
        {
            model.Categories = await GetCategoriesAsync(ct);
            return View(model);
        }

        var ev = await db.Events
            .Include(e => e.Venue)
            .FirstOrDefaultAsync(e => e.Id == model.Id, ct);

        if (ev is null) return RedirectToAction("Index");

        // Место проведения — найти или создать
        Venue? venue = null;
        if (!string.IsNullOrWhiteSpace(model.VenueName))
        {
            var venueName = model.VenueName.Trim();
            venue = await db.Venues
                .FirstOrDefaultAsync(v => v.Name == venueName, ct);

            if (venue is null)
            {
                venue = new Venue { Name = venueName };
                db.Venues.Add(venue);
                await db.SaveChangesAsync(ct);
            }
        }

        ev.Title = model.Title.Trim();
        ev.Description = model.Description?.Trim();
        ev.Goal = model.Goal?.Trim();
        ev.CategoryId = model.CategoryId;
        ev.VenueId = venue?.Id;

        await db.SaveChangesAsync(ct);

        TempData["Success"] = "Мероприятие обновлено";
        return RedirectToAction("Details", new { id = model.Id });
    }

    // POST /Events/Delete/5
    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Delete(int id, CancellationToken ct)
    {
        var userId = int.Parse(User.FindFirstValue(ClaimTypes.NameIdentifier)!);
        if (!await IsOrganizerAsync(id, userId, ct))
            return RedirectToAction("Index");

        var ev = await db.Events.FindAsync([id], ct);
        if (ev is null) return RedirectToAction("Index");

        // Сначала обнуляем FinalDateId чтобы снять самоссылку
        ev.FinalDateId = null;
        await db.SaveChangesAsync(ct);

        // Теперь безопасно удаляем (CASCADE удалит участников, даты, задачи)
        db.Events.Remove(ev);
        await db.SaveChangesAsync(ct);

        TempData["Success"] = "Мероприятие удалено";
        return RedirectToAction("Index");
    }

    // POST /Events/CreateInvite
    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> CreateInvite(
        int eventId, CancellationToken ct)
    {
        var userId = int.Parse(User.FindFirstValue(ClaimTypes.NameIdentifier)!);
        if (!await IsOrganizerAsync(eventId, userId, ct))
            return Forbid();

        // Удалить старые истёкшие приглашения
        var oldInvites = await db.Invitations
            .Where(i => i.EventId == eventId &&
                        i.ExpiresAt.HasValue &&
                        i.ExpiresAt < DateOnly.FromDateTime(DateTime.Today))
            .ToListAsync(ct);
        db.Invitations.RemoveRange(oldInvites);

        // Создать новое приглашение (7 дней)
        var token = Guid.NewGuid().ToString("N");
        db.Invitations.Add(new Invitation
        {
            EventId = eventId,
            CreatorId = userId,
            Token = token,
            CreatedAt = DateOnly.FromDateTime(DateTime.Today),
            ExpiresAt = DateOnly.FromDateTime(DateTime.Today.AddDays(7))
        });

        await db.SaveChangesAsync(ct);

        TempData["InviteLink"] = $"{Request.Scheme}://{Request.Host}/Events/Join/{token}";
        return RedirectToAction("Details", new { id = eventId, tab = "participants" });
    }

    // GET /Events/Join/{token}
    [HttpGet]
    [AllowAnonymous]
    public async Task<IActionResult> Join(
        string token, CancellationToken ct)
    {
        // Не авторизован — на логин с returnUrl
        if (User.Identity?.IsAuthenticated != true)
        {
            return RedirectToAction("Login", "Account",
                new { returnUrl = $"/Events/Join/{token}" });
        }

        var userId = int.Parse(
            User.FindFirstValue(ClaimTypes.NameIdentifier)!);

        var invite = await db.Invitations
            .Include(i => i.Event)
            .FirstOrDefaultAsync(i => i.Token == token, ct);

        if (invite is null)
        {
            TempData["Error"] = "Ссылка недействительна";
            return RedirectToAction("Index");
        }

        if (invite.ExpiresAt.HasValue &&
            invite.ExpiresAt < DateOnly.FromDateTime(DateTime.Today))
        {
            TempData["Error"] = "Срок действия ссылки истёк";
            return RedirectToAction("Index");
        }

        // Уже участник?
        bool already = await db.EventParticipants
            .AnyAsync(ep => ep.EventId == invite.EventId &&
                            ep.UserId == userId, ct);

        if (already)
            return RedirectToAction("Details",
                new { id = invite.EventId });

        // Добавить как участника
        var participantRole = await db.ParticipantRoles
            .FirstAsync(r => r.Name == "Участник", ct);

        db.EventParticipants.Add(new EventParticipant
        {
            EventId = invite.EventId,
            UserId = userId,
            RoleId = participantRole.Id,
            AddedAt = DateOnly.FromDateTime(DateTime.Today)
        });

        await db.SaveChangesAsync(ct);

        TempData["Success"] =
            $"Вы успешно вступили в мероприятие «{invite.Event.Title}»";

        return RedirectToAction("Details",
            new { id = invite.EventId });
    }

    // GET /Events/Guest — публичная страница для гостей
    [AllowAnonymous]
    [HttpGet]
    public IActionResult Guest()
    {
        return View();
    }

    // ── Хелпер: проверка организатора ────────────────────────────────
    private async Task<bool> IsOrganizerAsync(
        int eventId, int userId, CancellationToken ct)
    {
        var ev = await db.Events.FindAsync([eventId], ct);
        return ev?.OrganizerId == userId;
    }
}