using ArchKata.Core.Entities;
using ArchKata.Core.Enums;
using Microsoft.EntityFrameworkCore;

namespace ArchKata.Infrastructure.Data;

/// <summary>
/// Database context for the ArchKata application.
/// </summary>
public class ArchKataDbContext : DbContext
{
    public ArchKataDbContext(DbContextOptions<ArchKataDbContext> options) : base(options)
    {
    }

    public DbSet<Kata> Katas => Set<Kata>();
    public DbSet<Reviewer> Reviewers => Set<Reviewer>();
    public DbSet<Session> Sessions => Set<Session>();
    public DbSet<PhaseTransitionJob> PhaseTransitionJobs => Set<PhaseTransitionJob>();

    protected override void OnModelCreating(ModelBuilder modelBuilder)
    {
        base.OnModelCreating(modelBuilder);

        ConfigureKata(modelBuilder);
        ConfigureReviewer(modelBuilder);
        ConfigureSession(modelBuilder);
        ConfigurePhaseTransitionJob(modelBuilder);
    }

    private void ConfigureKata(ModelBuilder modelBuilder)
    {
        modelBuilder.Entity<Kata>(entity =>
        {
            entity.ToTable("katas");
            entity.HasKey(k => k.Id);
            
            entity.Property(k => k.Id)
                .HasColumnName("id")
                .ValueGeneratedOnAdd();
            
            entity.Property(k => k.Name)
                .HasColumnName("name")
                .IsRequired()
                .HasMaxLength(200);
            
            entity.Property(k => k.Description)
                .HasColumnName("description")
                .IsRequired();
            
            entity.Property(k => k.Story)
                .HasColumnName("story")
                .IsRequired();
            
            entity.Property(k => k.Requirement)
                .HasColumnName("requirement")
                .IsRequired();
            
            entity.Property(k => k.Constraint)
                .HasColumnName("constraint")
                .IsRequired();

            // Indexes
            entity.HasIndex(k => k.Name);
        });
    }

    private void ConfigureReviewer(ModelBuilder modelBuilder)
    {
        modelBuilder.Entity<Reviewer>(entity =>
        {
            entity.ToTable("reviewers");
            entity.HasKey(r => r.ReviewerId);
            
            entity.Property(r => r.ReviewerId)
                .HasColumnName("reviewer_id")
                .ValueGeneratedOnAdd();
            
            entity.Property(r => r.Name)
                .HasColumnName("name")
                .IsRequired()
                .HasMaxLength(200);
            
            entity.Property(r => r.SystemPrompt)
                .HasColumnName("system_prompt")
                .IsRequired();
        });
    }

    private void ConfigureSession(ModelBuilder modelBuilder)
    {
        modelBuilder.Entity<Session>(entity =>
        {
            entity.ToTable("sessions");
            entity.HasKey(s => s.Id);
            
            entity.Property(s => s.Id)
                .HasColumnName("id")
                .ValueGeneratedOnAdd();
            
            entity.Property(s => s.UserId)
                .HasColumnName("user_id")
                .IsRequired();
            
            entity.Property(s => s.Phase)
                .HasColumnName("phase")
                .HasConversion<string>()
                .IsRequired();
            
            entity.Property(s => s.CreatedAt)
                .HasColumnName("created_at")
                .IsRequired();

            // Relationship with Kata
            entity.HasOne(s => s.Kata)
                .WithMany()
                .HasForeignKey("kata_id")
                .OnDelete(DeleteBehavior.Restrict);

            // Owned type for SessionDesign (stored as JSON array)
            entity.OwnsMany(s => s.Design, design =>
            {
                design.ToJson("design");
            });

            // Owned type for SessionReview (stored as JSON array)
            entity.OwnsMany(s => s.Reviews, review =>
            {
                review.ToJson("reviews");
                
                // Nested owned type for ReviewerSnapshot within SessionReview
                review.OwnsOne(r => r.Reviewer);

                // Nested owned collection for DiscussMessage
                review.OwnsMany(r => r.Discuss);
            });

            // Indexes
            entity.HasIndex(s => s.UserId);
            entity.HasIndex(s => s.Phase);
            entity.HasIndex(s => s.CreatedAt);
        });
    }

    private void ConfigurePhaseTransitionJob(ModelBuilder modelBuilder)
    {
        modelBuilder.Entity<PhaseTransitionJob>(entity =>
        {
            entity.ToTable("phase_transition_jobs");
            entity.HasKey(j => j.JobId);
            
            entity.Property(j => j.JobId)
                .HasColumnName("job_id")
                .ValueGeneratedOnAdd();
            
            entity.Property(j => j.SessionId)
                .HasColumnName("session_id")
                .IsRequired();
            
            entity.Property(j => j.Status)
                .HasColumnName("status")
                .HasConversion<string>()
                .IsRequired();
            
            entity.Property(j => j.FromPhase)
                .HasColumnName("from_phase")
                .HasConversion<string>()
                .IsRequired();
            
            entity.Property(j => j.ToPhase)
                .HasColumnName("to_phase")
                .HasConversion<string>()
                .IsRequired();
            
            entity.Property(j => j.Error)
                .HasColumnName("error");
            
            entity.Property(j => j.CreatedAt)
                .HasColumnName("created_at")
                .IsRequired();
            
            entity.Property(j => j.UpdatedAt)
                .HasColumnName("updated_at")
                .IsRequired();

            // Indexes
            entity.HasIndex(j => j.SessionId);
            entity.HasIndex(j => j.Status);
            entity.HasIndex(j => j.CreatedAt);
        });
    }
}
