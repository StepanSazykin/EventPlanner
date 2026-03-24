using System;
using System.Collections.Generic;

namespace EventPlanner.Models.Generated;

public partial class Invitation
{
    public int Id { get; set; }

    public int EventId { get; set; }

    public int CreatorId { get; set; }

    public string Token { get; set; } = null!;

    public DateOnly CreatedAt { get; set; }

    public DateOnly? ExpiresAt { get; set; }

    public virtual User Creator { get; set; } = null!;

    public virtual Event Event { get; set; } = null!;
}
