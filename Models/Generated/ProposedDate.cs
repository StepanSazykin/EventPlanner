// File: Models/Generated/ProposedDate.cs
using System;
using System.Collections.Generic;

namespace EventPlanner.Models.Generated;

public partial class ProposedDate
{
    public int Id { get; set; }
    public int EventId { get; set; }
    public DateOnly ProposedDate1 { get; set; }
    public TimeOnly? ProposedTime { get; set; }
    public int? ProposedById { get; set; }

    public virtual Event Event { get; set; } = null!;
    public virtual User? ProposedBy { get; set; }
    public virtual ICollection<DateVote> DateVotes { get; set; } = new List<DateVote>();
}