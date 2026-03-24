using System;
using System.Collections.Generic;

namespace EventPlanner.Models.Generated;

public partial class Task
{
    public int Id { get; set; }

    public int EventId { get; set; }

    public string Description { get; set; } = null!;

    public int? AssigneeId { get; set; }

    public int StatusId { get; set; }

    public DateOnly CreatedAt { get; set; }
    public int? CreatedById { get; set; }
    public virtual User? CreatedBy { get; set; }

    public virtual User? Assignee { get; set; }

    public virtual Event Event { get; set; } = null!;

    public virtual TaskStatus Status { get; set; } = null!;
}
