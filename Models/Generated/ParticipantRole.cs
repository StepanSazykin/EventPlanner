using System;
using System.Collections.Generic;

namespace EventPlanner.Models.Generated;

public partial class ParticipantRole
{
    public int Id { get; set; }

    public string Name { get; set; } = null!;

    public virtual ICollection<EventParticipant> EventParticipants { get; set; } = new List<EventParticipant>();
}
