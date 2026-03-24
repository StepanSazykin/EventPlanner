using System;
using System.Collections.Generic;

namespace EventPlanner.Models.Generated;

public partial class Event
{
    public int Id { get; set; }

    public string Title { get; set; } = null!;

    public string? Description { get; set; }

    public string? Goal { get; set; }

    public int OrganizerId { get; set; }

    public int StatusId { get; set; }

    public int? CategoryId { get; set; }

    public int? VenueId { get; set; }

    public DateOnly CreatedAt { get; set; }
    public int? FinalDateId { get; set; }
    public virtual ProposedDate? FinalDate { get; set; }

    public virtual EventCategory? Category { get; set; }

    public virtual ICollection<EventParticipant> EventParticipants { get; set; } = new List<EventParticipant>();

    public virtual ICollection<Invitation> Invitations { get; set; } = new List<Invitation>();

    public virtual User Organizer { get; set; } = null!;

    public virtual ICollection<ProposedDate> ProposedDates { get; set; } = new List<ProposedDate>();

    public virtual EventStatus Status { get; set; } = null!;

    public virtual ICollection<Task> Tasks { get; set; } = new List<Task>();

    public virtual Venue? Venue { get; set; }
}
