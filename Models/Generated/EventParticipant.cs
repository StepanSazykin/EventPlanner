using System;
using System.Collections.Generic;

namespace EventPlanner.Models.Generated;

public partial class EventParticipant
{
    public int Id { get; set; }

    public int EventId { get; set; }

    public int UserId { get; set; }

    public int RoleId { get; set; }

    public DateOnly AddedAt { get; set; }

    public virtual Event Event { get; set; } = null!;

    public virtual ParticipantRole Role { get; set; } = null!;

    public virtual User User { get; set; } = null!;
}
