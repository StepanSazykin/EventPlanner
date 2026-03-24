using System;
using System.Collections.Generic;

namespace EventPlanner.Models.Generated;

public partial class User
{
    public int Id { get; set; }

    public string Login { get; set; } = null!;

    public string Password { get; set; } = null!;

    public string Email { get; set; } = null!;
    public bool IsPublic { get; set; }

    public DateOnly RegistrationDate { get; set; }

    public DateOnly? LastLoginDate { get; set; }

    public virtual ICollection<EventParticipant> EventParticipants { get; set; } = new List<EventParticipant>();

    public virtual ICollection<Event> Events { get; set; } = new List<Event>();

    public virtual ICollection<Invitation> Invitations { get; set; } = new List<Invitation>();

    public virtual ICollection<Task> Tasks { get; set; } = new List<Task>();

    public virtual ICollection<DateVote> DateVotes { get; set; } = new List<DateVote>();
    public virtual ICollection<ProposedDate> ProposedDates { get; set; } = new List<ProposedDate>();
}
