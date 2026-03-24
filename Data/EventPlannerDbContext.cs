// File: Data/EventPlannerDbContext.cs

using EventPlanner.Models.Generated;
using Microsoft.EntityFrameworkCore;
using Task = EventPlanner.Models.Generated.Task;
using TaskStatus = EventPlanner.Models.Generated.TaskStatus;

namespace EventPlanner.Data;

public partial class EventPlannerDbContext : DbContext
{
    public EventPlannerDbContext(DbContextOptions<EventPlannerDbContext> options)
        : base(options) { }

    public virtual DbSet<Event> Events { get; set; }
    public virtual DbSet<EventCategory> EventCategories { get; set; }
    public virtual DbSet<EventParticipant> EventParticipants { get; set; }
    public virtual DbSet<EventStatus> EventStatuses { get; set; }
    public virtual DbSet<Invitation> Invitations { get; set; }
    public virtual DbSet<ParticipantRole> ParticipantRoles { get; set; }
    public virtual DbSet<ProposedDate> ProposedDates { get; set; }
    public virtual DbSet<DateVote> DateVotes { get; set; }
    public virtual DbSet<Task> Tasks { get; set; }
    public virtual DbSet<TaskStatus> TaskStatuses { get; set; }
    public virtual DbSet<User> Users { get; set; }
    public virtual DbSet<Venue> Venues { get; set; }

    protected override void OnModelCreating(ModelBuilder modelBuilder)
    {
        modelBuilder.Entity<Event>(entity =>
        {
            entity.HasKey(e => e.Id).HasName("PK__Events__3214EC27D621D747");
            entity.Property(e => e.Id).HasColumnName("ID");
            entity.Property(e => e.CategoryId).HasColumnName("Category_ID");
            entity.Property(e => e.Goal).HasMaxLength(255);
            entity.Property(e => e.OrganizerId).HasColumnName("Organizer_ID");
            entity.Property(e => e.StatusId).HasColumnName("Status_ID");
            entity.Property(e => e.Title).HasMaxLength(100);
            entity.Property(e => e.VenueId).HasColumnName("Venue_ID");
            entity.Property(e => e.FinalDateId).HasColumnName("FinalDate_ID");

            entity.HasOne(d => d.Category).WithMany(p => p.Events)
                .HasForeignKey(d => d.CategoryId)
                .HasConstraintName("FK_Events_Categories");
            entity.HasOne(d => d.Organizer).WithMany(p => p.Events)
                .HasForeignKey(d => d.OrganizerId)
                .OnDelete(DeleteBehavior.ClientSetNull)
                .HasConstraintName("FK_Events_Users");
            entity.HasOne(d => d.Status).WithMany(p => p.Events)
                .HasForeignKey(d => d.StatusId)
                .OnDelete(DeleteBehavior.ClientSetNull)
                .HasConstraintName("FK_Events_Statuses");
            entity.HasOne(d => d.Venue).WithMany(p => p.Events)
                .HasForeignKey(d => d.VenueId)
                .HasConstraintName("FK_Events_Venues");
            entity.HasOne(d => d.FinalDate).WithMany()
                .HasForeignKey(d => d.FinalDateId)
                .OnDelete(DeleteBehavior.ClientSetNull)
                .HasConstraintName("FK_Events_FinalDate");
        });

        modelBuilder.Entity<EventCategory>(entity =>
        {
            entity.HasKey(e => e.Id).HasName("PK__Event_Ca__3214EC2714380877");
            entity.ToTable("Event_Categories");
            entity.HasIndex(e => e.Name, "UQ__Event_Ca__737584F614EE466A").IsUnique();
            entity.Property(e => e.Id).HasColumnName("ID");
            entity.Property(e => e.Name).HasMaxLength(100);
        });

        modelBuilder.Entity<EventParticipant>(entity =>
        {
            entity.HasKey(e => e.Id).HasName("PK__Event_Pa__3214EC27AAAA4F33");
            entity.ToTable("Event_Participants");
            entity.HasIndex(e => new { e.EventId, e.UserId },
                "UQ_Participants_EventUser").IsUnique();
            entity.Property(e => e.Id).HasColumnName("ID");
            entity.Property(e => e.EventId).HasColumnName("Event_ID");
            entity.Property(e => e.RoleId).HasColumnName("Role_ID");
            entity.Property(e => e.UserId).HasColumnName("User_ID");

            entity.HasOne(d => d.Event).WithMany(p => p.EventParticipants)
                .HasForeignKey(d => d.EventId)
                .HasConstraintName("FK_Participants_Events");
            entity.HasOne(d => d.Role).WithMany(p => p.EventParticipants)
                .HasForeignKey(d => d.RoleId)
                .OnDelete(DeleteBehavior.ClientSetNull)
                .HasConstraintName("FK_Participants_Roles");
            entity.HasOne(d => d.User).WithMany(p => p.EventParticipants)
                .HasForeignKey(d => d.UserId)
                .OnDelete(DeleteBehavior.ClientSetNull)
                .HasConstraintName("FK_Participants_Users");
        });

        modelBuilder.Entity<EventStatus>(entity =>
        {
            entity.HasKey(e => e.Id).HasName("PK__Event_St__3214EC27C636DD2E");
            entity.ToTable("Event_Statuses");
            entity.HasIndex(e => e.Name, "UQ__Event_St__737584F6E670396A").IsUnique();
            entity.Property(e => e.Id).HasColumnName("ID");
            entity.Property(e => e.Name).HasMaxLength(50);
        });

        modelBuilder.Entity<Invitation>(entity =>
        {
            entity.HasKey(e => e.Id).HasName("PK__Invitati__3214EC274E055A21");
            entity.HasIndex(e => e.Token, "UQ__Invitati__1EB4F81704970787").IsUnique();
            entity.Property(e => e.Id).HasColumnName("ID");
            entity.Property(e => e.CreatorId).HasColumnName("Creator_ID");
            entity.Property(e => e.EventId).HasColumnName("Event_ID");
            entity.Property(e => e.Token).HasMaxLength(255);

            entity.HasOne(d => d.Creator).WithMany(p => p.Invitations)
                .HasForeignKey(d => d.CreatorId)
                .OnDelete(DeleteBehavior.ClientSetNull)
                .HasConstraintName("FK_Invitations_Users");
            entity.HasOne(d => d.Event).WithMany(p => p.Invitations)
                .HasForeignKey(d => d.EventId)
                .HasConstraintName("FK_Invitations_Events");
        });

        modelBuilder.Entity<ParticipantRole>(entity =>
        {
            entity.HasKey(e => e.Id).HasName("PK__Particip__3214EC27BD01806D");
            entity.ToTable("Participant_Roles");
            entity.HasIndex(e => e.Name, "UQ__Particip__737584F61113C489").IsUnique();
            entity.Property(e => e.Id).HasColumnName("ID");
            entity.Property(e => e.Name).HasMaxLength(50);
        });

        modelBuilder.Entity<ProposedDate>(entity =>
        {
            entity.HasKey(e => e.Id).HasName("PK__Proposed__3214EC27EC0BBD4F");
            entity.ToTable("Proposed_Dates");
            entity.Property(e => e.Id).HasColumnName("ID");
            entity.Property(e => e.EventId).HasColumnName("Event_ID");
            entity.Property(e => e.ProposedDate1).HasColumnName("ProposedDate");
            entity.Property(e => e.ProposedById).HasColumnName("ProposedBy_ID");

            entity.HasOne(d => d.Event).WithMany(p => p.ProposedDates)
                .HasForeignKey(d => d.EventId)
                .HasConstraintName("FK_ProposedDates_Events");
            entity.HasOne(d => d.ProposedBy).WithMany(p => p.ProposedDates)
                .HasForeignKey(d => d.ProposedById)
                .OnDelete(DeleteBehavior.ClientSetNull)
                .HasConstraintName("FK_ProposedDates_Users");
        });

        modelBuilder.Entity<DateVote>(entity =>
        {
            entity.ToTable("Date_Votes");
            entity.HasKey(e => new { e.DateId, e.UserId })
                .HasName("PK_DateVotes");
            entity.Property(e => e.DateId).HasColumnName("Date_ID");
            entity.Property(e => e.UserId).HasColumnName("User_ID");
            entity.Property(e => e.VotedAt).HasColumnName("VotedAt");
            entity.Property(e => e.ChangedCount).HasColumnName("ChangedCount");

            entity.HasOne(d => d.Date).WithMany(p => p.DateVotes)
                .HasForeignKey(d => d.DateId)
                .HasConstraintName("FK_Votes_Dates");
            entity.HasOne(d => d.User).WithMany(p => p.DateVotes)
                .HasForeignKey(d => d.UserId)
                .OnDelete(DeleteBehavior.ClientSetNull)
                .HasConstraintName("FK_Votes_Users");
        });

        modelBuilder.Entity<Task>(entity =>
        {
            entity.HasKey(e => e.Id).HasName("PK__Tasks__3214EC2752DFA313");
            entity.ToTable("Tasks");
            entity.Property(e => e.Id).HasColumnName("ID");
            entity.Property(e => e.AssigneeId).HasColumnName("Assignee_ID");
            entity.Property(e => e.EventId).HasColumnName("Event_ID");
            entity.Property(e => e.StatusId).HasColumnName("Status_ID");
            entity.Property(e => e.CreatedById).HasColumnName("CreatedBy_ID");

            entity.HasOne(d => d.CreatedBy).WithMany()
                .HasForeignKey(d => d.CreatedById)
                .OnDelete(DeleteBehavior.ClientSetNull)
                .HasConstraintName("FK_Tasks_CreatedBy");
            entity.HasOne(d => d.Assignee).WithMany(p => p.Tasks)
                .HasForeignKey(d => d.AssigneeId)
                .HasConstraintName("FK_Tasks_Assignee");
            entity.HasOne(d => d.Event).WithMany(p => p.Tasks)
                .HasForeignKey(d => d.EventId)
                .HasConstraintName("FK_Tasks_Events");
            entity.HasOne(d => d.Status).WithMany(p => p.Tasks)
                .HasForeignKey(d => d.StatusId)
                .OnDelete(DeleteBehavior.ClientSetNull)
                .HasConstraintName("FK_Tasks_Statuses");
        });

        modelBuilder.Entity<TaskStatus>(entity =>
        {
            entity.HasKey(e => e.Id).HasName("PK__Task_Sta__3214EC270469F4AF");
            entity.ToTable("Task_Statuses");
            entity.HasIndex(e => e.Name, "UQ__Task_Sta__737584F6AB62DDCE").IsUnique();
            entity.Property(e => e.Id).HasColumnName("ID");
            entity.Property(e => e.Name).HasMaxLength(50);
        });

        modelBuilder.Entity<User>(entity =>
        {
            entity.HasKey(e => e.Id).HasName("PK__Users__3214EC27B340445E");
            entity.HasIndex(e => e.Login, "UQ__Users__5E55825B21A64159").IsUnique();
            entity.HasIndex(e => e.Email, "UQ__Users__A9D10534709451E3").IsUnique();
            entity.Property(e => e.Id).HasColumnName("ID");
            entity.Property(e => e.Email).HasMaxLength(100);
            entity.Property(e => e.Login).HasMaxLength(50);
            entity.Property(e => e.Password).HasMaxLength(255);
        });

        modelBuilder.Entity<Venue>(entity =>
        {
            entity.HasKey(e => e.Id).HasName("PK__Venues__3214EC27C582ED2E");
            entity.HasIndex(e => e.Name, "UQ__Venues__737584F6824CB89A").IsUnique();
            entity.Property(e => e.Id).HasColumnName("ID");
            entity.Property(e => e.Name).HasMaxLength(255);
        });

        OnModelCreatingPartial(modelBuilder);
    }

    partial void OnModelCreatingPartial(ModelBuilder modelBuilder);
}