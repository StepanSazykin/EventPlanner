// File: Models/Generated/DateVote.cs
using System;

namespace EventPlanner.Models.Generated;

public partial class DateVote
{
    public int DateId { get; set; }
    public int UserId { get; set; }
    public DateTime VotedAt { get; set; }
    public int ChangedCount { get; set; }

    public virtual ProposedDate Date { get; set; } = null!;
    public virtual User User { get; set; } = null!;
}