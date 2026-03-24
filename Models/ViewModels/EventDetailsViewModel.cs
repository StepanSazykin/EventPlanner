using Microsoft.AspNetCore.Mvc.Rendering;

namespace EventPlanner.Models.ViewModels;

public class EventDetailsViewModel
{
    public int Id { get; set; }
    public string Title { get; set; } = string.Empty;
    public string? Description { get; set; }
    public string? Goal { get; set; }
    public string? VenueName { get; set; }
    public string StatusName { get; set; } = string.Empty;
    public bool IsOrganizer { get; set; }
    public string ActiveTab { get; set; } = "participants";

    // Итоговая дата
    public int? FinalDateId { get; set; }
    public string? FinalDateStr { get; set; }

    // Участники
    public List<ParticipantRowVm> Participants { get; set; } = [];
    public int TotalParticipants => Participants.Count;

    // Даты
    public List<ProposedDateVm> ProposedDates { get; set; } = [];
    public bool UserHasVoted { get; set; }
    public bool AllVoted { get; set; }

    // Задачи
    public List<TaskRowVm> Tasks { get; set; } = [];
    public int TotalTasks => Tasks.Count;
    public int DoneTasks => Tasks.Count(t => t.IsDone);
    public int ProgressPct => TotalTasks == 0 ? 0
        : (int)Math.Round(DoneTasks * 100.0 / TotalTasks);

    public List<SelectListItem> ParticipantOptions { get; set; } = [];
    public List<SelectListItem> AssignableOptions { get; set; } = [];

    // Текущий пользователь
    public int CurrentUserId { get; set; }
}

public class ParticipantRowVm
{
    public int UserId { get; set; }
    public string Login { get; set; } = string.Empty;
    public string RoleName { get; set; } = string.Empty;
    public string AddedAt { get; set; } = string.Empty;
}

public class ProposedDateVm
{
    public int Id { get; set; }
    public DateOnly Date { get; set; }
    public TimeOnly? Time { get; set; }
    public int VoteCount { get; set; }
    public bool IsLeader { get; set; }
    public bool UserVoted { get; set; }
    public string? ProposedByLogin { get; set; }
    public bool IsFinal { get; set; }

    // Детали голосов
    public List<VoteDetailVm> VoteDetails { get; set; } = [];
}

public class VoteDetailVm
{
    public string Login { get; set; } = string.Empty;
    public DateTime VotedAt { get; set; }
    public int ChangedCount { get; set; }
}

public class TaskRowVm
{
    public int Id { get; set; }
    public string Description { get; set; } = string.Empty;
    public int? AssigneeId { get; set; }
    public string? AssigneeName { get; set; }
    public int? CreatedById { get; set; }
    public bool IsDone { get; set; }
    public bool CanComplete { get; set; }
    public bool CanDelete { get; set; }
    public bool CanAssign { get; set; }
}