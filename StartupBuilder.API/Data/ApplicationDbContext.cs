using Microsoft.EntityFrameworkCore;
using StartupBuilder.API.Models;

namespace StartupBuilder.API.Data;

public class ApplicationDbContext : DbContext
{
    public ApplicationDbContext(DbContextOptions<ApplicationDbContext> options) : base(options) { }

    // Legacy user model (keeping for existing data)
    public DbSet<User> LegacyUsers { get; set; }
    
    // New authentication models
    public DbSet<ApplicationUser> Users { get; set; }
    public DbSet<Course> Courses { get; set; }
    public DbSet<Batch> Batches { get; set; }
    public DbSet<StudentEnrollment> StudentEnrollments { get; set; }
    public DbSet<Grade> Grades { get; set; }
    public DbSet<Announcement> Announcements { get; set; }
    
    // Existing models
    public DbSet<Problem> Problems { get; set; }
    public DbSet<Concept> Concepts { get; set; }
    public DbSet<Validation> Validations { get; set; }
    public DbSet<Evangelist> Evangelists { get; set; }
    public DbSet<EvangelistInteraction> EvangelistInteractions { get; set; }
    public DbSet<EvangelistReport> EvangelistReports { get; set; }
    public DbSet<Journey> Journeys { get; set; }
    public DbSet<Step> Steps { get; set; }
    public DbSet<Models.Action> Actions { get; set; }
    public DbSet<Workflow> Workflows { get; set; }
    public DbSet<EvangelistFeedback> EvangelistFeedbacks { get; set; }
    public DbSet<MVP> MVPs { get; set; }

    protected override void OnModelCreating(ModelBuilder modelBuilder)
    {
        base.OnModelCreating(modelBuilder);

        // Legacy User entity configuration (renamed table to avoid conflicts)
        modelBuilder.Entity<User>(entity =>
        {
            entity.ToTable("LegacyUsers");
            entity.HasKey(e => e.Id);
            entity.Property(e => e.Id).HasMaxLength(255);
            entity.Property(e => e.Email).HasMaxLength(255);
            entity.Property(e => e.FirstName).HasMaxLength(255);
            entity.Property(e => e.LastName).HasMaxLength(255);
            entity.Property(e => e.ProfileImageUrl).HasMaxLength(500);
            entity.Property(e => e.CreatedAt).HasDefaultValueSql("CURRENT_TIMESTAMP");
            entity.Property(e => e.UpdatedAt).HasDefaultValueSql("CURRENT_TIMESTAMP");
            entity.HasIndex(e => e.Email).IsUnique();
        });

        // ApplicationUser entity configuration
        modelBuilder.Entity<ApplicationUser>(entity =>
        {
            entity.ToTable("Users");
            entity.HasKey(e => e.Id);
            entity.Property(e => e.Email).HasMaxLength(255).IsRequired();
            entity.Property(e => e.FirstName).HasMaxLength(255).IsRequired();
            entity.Property(e => e.LastName).HasMaxLength(255).IsRequired();
            entity.Property(e => e.Role).IsRequired();
            entity.Property(e => e.PasswordHash).HasMaxLength(500);
            entity.Property(e => e.PasswordResetToken).HasMaxLength(500);
            entity.Property(e => e.CreatedAt).HasDefaultValueSql("CURRENT_TIMESTAMP");
            entity.HasIndex(e => e.Email).IsUnique();
        });

        // Course entity configuration
        modelBuilder.Entity<Course>(entity =>
        {
            entity.HasKey(e => e.Id);
            entity.Property(e => e.Name).HasMaxLength(255).IsRequired();
            entity.Property(e => e.Description).HasColumnType("text");
            entity.Property(e => e.CreatedAt).HasDefaultValueSql("CURRENT_TIMESTAMP");
            
            entity.HasOne(e => e.CreatedBy)
                  .WithMany(u => u.CoursesCreated)
                  .HasForeignKey(e => e.CreatedByUserId)
                  .OnDelete(DeleteBehavior.Restrict);
        });

        // Batch entity configuration
        modelBuilder.Entity<Batch>(entity =>
        {
            entity.HasKey(e => e.Id);
            entity.Property(e => e.Name).HasMaxLength(255).IsRequired();
            entity.Property(e => e.CreatedAt).HasDefaultValueSql("CURRENT_TIMESTAMP");
            
            entity.HasOne(e => e.Course)
                  .WithMany(c => c.Batches)
                  .HasForeignKey(e => e.CourseId)
                  .OnDelete(DeleteBehavior.Restrict);
                  
            entity.HasOne(e => e.Professor)
                  .WithMany(u => u.BatchesCreated)
                  .HasForeignKey(e => e.ProfessorId)
                  .OnDelete(DeleteBehavior.Restrict);
        });

        // StudentEnrollment entity configuration
        modelBuilder.Entity<StudentEnrollment>(entity =>
        {
            entity.HasKey(e => e.Id);
            entity.Property(e => e.EnrolledAt).HasDefaultValueSql("CURRENT_TIMESTAMP");
            entity.Property(e => e.ProbationReason).HasColumnType("text");
            
            entity.HasOne(e => e.Student)
                  .WithMany(u => u.Enrollments)
                  .HasForeignKey(e => e.StudentId)
                  .OnDelete(DeleteBehavior.Restrict);
                  
            entity.HasOne(e => e.Batch)
                  .WithMany(b => b.Enrollments)
                  .HasForeignKey(e => e.BatchId)
                  .OnDelete(DeleteBehavior.Cascade);
        });

        // Grade entity configuration
        modelBuilder.Entity<Grade>(entity =>
        {
            entity.HasKey(e => e.Id);
            entity.Property(e => e.AssignmentName).HasMaxLength(255).IsRequired();
            entity.Property(e => e.Score).HasColumnType("decimal(5,2)");
            entity.Property(e => e.MaxScore).HasColumnType("decimal(5,2)");
            entity.Property(e => e.Comments).HasColumnType("text");
            entity.Property(e => e.GradedAt).HasDefaultValueSql("CURRENT_TIMESTAMP");
            
            entity.HasOne(e => e.Student)
                  .WithMany(u => u.Grades)
                  .HasForeignKey(e => e.StudentId)
                  .OnDelete(DeleteBehavior.Restrict);
                  
            entity.HasOne(e => e.Enrollment)
                  .WithMany(en => en.Grades)
                  .HasForeignKey(e => e.EnrollmentId)
                  .OnDelete(DeleteBehavior.Cascade);
                  
            entity.HasOne(e => e.GradedBy)
                  .WithMany()
                  .HasForeignKey(e => e.GradedByUserId)
                  .OnDelete(DeleteBehavior.Restrict);
        });

        // Announcement entity configuration
        modelBuilder.Entity<Announcement>(entity =>
        {
            entity.HasKey(e => e.Id);
            entity.Property(e => e.Title).HasMaxLength(255).IsRequired();
            entity.Property(e => e.Content).HasColumnType("text").IsRequired();
            entity.Property(e => e.CreatedAt).HasDefaultValueSql("CURRENT_TIMESTAMP");
            
            entity.HasOne(e => e.CreatedBy)
                  .WithMany()
                  .HasForeignKey(e => e.CreatedByUserId)
                  .OnDelete(DeleteBehavior.Restrict);
                  
            entity.HasOne(e => e.Batch)
                  .WithMany()
                  .HasForeignKey(e => e.BatchId)
                  .OnDelete(DeleteBehavior.Cascade);
        });

        // Problem entity configuration
        modelBuilder.Entity<Problem>(entity =>
        {
            entity.HasKey(e => e.Id);
            entity.Property(e => e.Id).ValueGeneratedOnAdd();
            entity.Property(e => e.UserId).HasMaxLength(255).IsRequired();
            entity.Property(e => e.Title).HasMaxLength(500).IsRequired();
            entity.Property(e => e.Description).HasColumnType("text");
            entity.Property(e => e.Domain).HasMaxLength(100);
            entity.Property(e => e.Tags).HasColumnType("text[]");
            entity.Property(e => e.CreatedAt).HasDefaultValueSql("CURRENT_TIMESTAMP");
            entity.Property(e => e.UpdatedAt).HasDefaultValueSql("CURRENT_TIMESTAMP");
            
            entity.HasOne<User>()
                  .WithMany()
                  .HasForeignKey(e => e.UserId)
                  .OnDelete(DeleteBehavior.Cascade);
        });

        // Validation entity configuration
        modelBuilder.Entity<Validation>(entity =>
        {
            entity.HasKey(e => e.Id);
            entity.Property(e => e.Id).ValueGeneratedOnAdd();
            entity.Property(e => e.UserId).HasMaxLength(255).IsRequired();
            entity.Property(e => e.ProblemId);
            entity.Property(e => e.Name).HasColumnType("text").IsRequired();
            entity.Property(e => e.Description).HasColumnType("text");
            entity.Property(e => e.ProblemStatement).HasColumnType("text");
            entity.Property(e => e.TargetCustomer).HasColumnType("text");
            entity.Property(e => e.ValueProposition).HasColumnType("text");
            entity.Property(e => e.Solution).HasColumnType("text");
            entity.Property(e => e.TeamCredibility).HasColumnType("text");
            entity.Property(e => e.MarketAnalysis).HasColumnType("text");
            entity.Property(e => e.CompetitiveAdvantage).HasColumnType("text");
            entity.Property(e => e.BusinessModel).HasColumnType("text");
            entity.Property(e => e.Tags).HasColumnType("text[]");
            entity.Property(e => e.CreatedAt).HasDefaultValueSql("CURRENT_TIMESTAMP");
            entity.Property(e => e.UpdatedAt).HasDefaultValueSql("CURRENT_TIMESTAMP");

            entity.HasOne<User>()
                  .WithMany()
                  .HasForeignKey(e => e.UserId)
                  .OnDelete(DeleteBehavior.Cascade);

            entity.HasOne<Problem>()
                  .WithMany()
                  .HasForeignKey(e => e.ProblemId)
                  .OnDelete(DeleteBehavior.SetNull);
        });

        // Journey entity configuration
        modelBuilder.Entity<Journey>(entity =>
        {
            entity.HasKey(e => e.Id);
            entity.Property(e => e.Id).ValueGeneratedOnAdd();
            entity.Property(e => e.UserId).HasMaxLength(255).IsRequired();
            entity.Property(e => e.ValidationId).IsRequired();
            entity.Property(e => e.Name).HasMaxLength(255).IsRequired();
            entity.Property(e => e.Description).HasColumnType("text");
            entity.Property(e => e.CreatedAt).HasDefaultValueSql("CURRENT_TIMESTAMP");
            entity.Property(e => e.UpdatedAt).HasDefaultValueSql("CURRENT_TIMESTAMP");

            entity.HasOne<User>()
                  .WithMany()
                  .HasForeignKey(e => e.UserId)
                  .OnDelete(DeleteBehavior.Cascade);

            entity.HasOne<Validation>()
                  .WithMany()
                  .HasForeignKey(e => e.ValidationId)
                  .OnDelete(DeleteBehavior.Cascade);
        });

        // Step entity configuration
        modelBuilder.Entity<Step>(entity =>
        {
            entity.HasKey(e => e.Id);
            entity.Property(e => e.Id).ValueGeneratedOnAdd();
            entity.Property(e => e.JourneyId).IsRequired();
            entity.Property(e => e.Name).HasMaxLength(255).IsRequired();
            entity.Property(e => e.Location).HasMaxLength(255);
            entity.Property(e => e.Information).HasColumnType("text");
            entity.Property(e => e.Order).IsRequired();
            entity.Property(e => e.CreatedAt).HasDefaultValueSql("CURRENT_TIMESTAMP");
            entity.Property(e => e.UpdatedAt).HasDefaultValueSql("CURRENT_TIMESTAMP");

            entity.HasOne<Journey>()
                  .WithMany()
                  .HasForeignKey(e => e.JourneyId)
                  .OnDelete(DeleteBehavior.Cascade);
        });

        // Action entity configuration
        modelBuilder.Entity<Models.Action>(entity =>
        {
            entity.HasKey(e => e.Id);
            entity.Property(e => e.Id).ValueGeneratedOnAdd();
            entity.Property(e => e.StepId).IsRequired();
            entity.Property(e => e.Text).HasMaxLength(500).IsRequired();
            entity.Property(e => e.Description).HasColumnType("text");
            entity.Property(e => e.TargetStepId);
            entity.Property(e => e.CreatedAt).HasDefaultValueSql("CURRENT_TIMESTAMP");
            entity.Property(e => e.UpdatedAt).HasDefaultValueSql("CURRENT_TIMESTAMP");

            entity.HasOne<Step>()
                  .WithMany()
                  .HasForeignKey(e => e.StepId)
                  .OnDelete(DeleteBehavior.Cascade);
        });

        // Workflow entity configuration
        modelBuilder.Entity<Workflow>(entity =>
        {
            entity.HasKey(e => e.Id);
            entity.Property(e => e.Id).ValueGeneratedOnAdd();
            entity.Property(e => e.StepId).IsRequired();
            entity.Property(e => e.Name).HasMaxLength(255).IsRequired();
            entity.Property(e => e.Description).HasColumnType("text");
            entity.Property(e => e.CreatedAt).HasDefaultValueSql("CURRENT_TIMESTAMP");
            entity.Property(e => e.UpdatedAt).HasDefaultValueSql("CURRENT_TIMESTAMP");

            entity.HasOne<Step>()
                  .WithMany()
                  .HasForeignKey(e => e.StepId)
                  .OnDelete(DeleteBehavior.Cascade);
        });

        // EvangelistFeedback entity configuration
        modelBuilder.Entity<EvangelistFeedback>(entity =>
        {
            entity.HasKey(e => e.Id);
            entity.Property(e => e.Id).ValueGeneratedOnAdd();
            entity.Property(e => e.ValidationId).IsRequired();
            entity.Property(e => e.PhaseId).HasMaxLength(100).IsRequired();
            entity.Property(e => e.Response).HasColumnType("text").IsRequired();
            entity.Property(e => e.CreatedAt).HasDefaultValueSql("CURRENT_TIMESTAMP");
            entity.Property(e => e.UpdatedAt).HasDefaultValueSql("CURRENT_TIMESTAMP");

            entity.HasOne<Validation>()
                  .WithMany()
                  .HasForeignKey(e => e.ValidationId)
                  .OnDelete(DeleteBehavior.Cascade);
        });

        // Evangelist entity configuration
        modelBuilder.Entity<Evangelist>(entity =>
        {
            entity.HasKey(e => e.Id);
            entity.Property(e => e.Id).ValueGeneratedOnAdd();
            entity.Property(e => e.ValidationId).IsRequired();
            entity.Property(e => e.Name).HasMaxLength(255).IsRequired();
            entity.Property(e => e.Email).HasMaxLength(255);
            entity.Property(e => e.BackgroundInfo).HasColumnType("text");
            entity.Property(e => e.ExperienceLevel).HasMaxLength(100);
            entity.Property(e => e.PainPoints).HasColumnType("text");
            entity.Property(e => e.Status).HasMaxLength(50).HasDefaultValue("Not Started");
            entity.Property(e => e.ShareToken).HasMaxLength(255).IsRequired();
            entity.Property(e => e.TotalSessions).HasDefaultValue(0);
            entity.Property(e => e.LastInteraction);
            entity.Property(e => e.CreatedAt).HasDefaultValueSql("CURRENT_TIMESTAMP");
            entity.Property(e => e.UpdatedAt).HasDefaultValueSql("CURRENT_TIMESTAMP");

            entity.HasOne(e => e.Validation)
                  .WithMany()
                  .HasForeignKey(e => e.ValidationId)
                  .OnDelete(DeleteBehavior.Cascade);

            entity.HasIndex(e => e.ShareToken).IsUnique();
        });

        // EvangelistInteraction entity configuration
        modelBuilder.Entity<EvangelistInteraction>(entity =>
        {
            entity.HasKey(e => e.Id);
            entity.Property(e => e.Id).ValueGeneratedOnAdd();
            entity.Property(e => e.EvangelistId).IsRequired();
            entity.Property(e => e.SessionId).HasMaxLength(255).IsRequired();
            entity.Property(e => e.ChatHistory).HasColumnType("text").IsRequired();
            entity.Property(e => e.FeedbackSummary).HasColumnType("text");
            entity.Property(e => e.SentimentScore).HasColumnType("decimal(3,2)");
            entity.Property(e => e.KeyInsights).HasColumnType("text");
            entity.Property(e => e.PainPointsIdentified).HasColumnType("text");
            entity.Property(e => e.SolutionFeedback).HasColumnType("text");
            entity.Property(e => e.WillingnessToPay).HasMaxLength(100);
            entity.Property(e => e.SessionDurationMinutes).HasDefaultValue(0);
            entity.Property(e => e.CompletionStatus).HasMaxLength(50).HasDefaultValue("In Progress");
            entity.Property(e => e.CreatedAt).HasDefaultValueSql("CURRENT_TIMESTAMP");
            entity.Property(e => e.UpdatedAt).HasDefaultValueSql("CURRENT_TIMESTAMP");

            entity.HasOne(e => e.Evangelist)
                  .WithMany(e => e.Interactions)
                  .HasForeignKey(e => e.EvangelistId)
                  .OnDelete(DeleteBehavior.Cascade);

            entity.HasIndex(e => e.SessionId).IsUnique();
        });

        // EvangelistReport entity configuration
        modelBuilder.Entity<EvangelistReport>(entity =>
        {
            entity.HasKey(e => e.Id);
            entity.Property(e => e.Id).ValueGeneratedOnAdd();
            entity.Property(e => e.ValidationId).IsRequired();
            entity.Property(e => e.SynthesisSummary).HasColumnType("text");
            entity.Property(e => e.ChristensenAnalysis).HasColumnType("text");
            entity.Property(e => e.CorePainPoints).HasColumnType("text");
            entity.Property(e => e.RisksAndFlags).HasColumnType("text");
            entity.Property(e => e.Opportunities).HasColumnType("text");
            entity.Property(e => e.PivotSuggestions).HasColumnType("text");
            entity.Property(e => e.Recommendation).HasMaxLength(50).HasDefaultValue("Pending");
            entity.Property(e => e.ConfidenceScore).HasColumnType("decimal(3,2)");
            entity.Property(e => e.TotalEvangelists).HasDefaultValue(0);
            entity.Property(e => e.CompletedInteractions).HasDefaultValue(0);
            entity.Property(e => e.AverageSentiment).HasColumnType("decimal(3,2)");
            entity.Property(e => e.GeneratedAt).HasDefaultValueSql("CURRENT_TIMESTAMP");
            entity.Property(e => e.UpdatedAt).HasDefaultValueSql("CURRENT_TIMESTAMP");

            entity.HasOne(e => e.Validation)
                  .WithMany()
                  .HasForeignKey(e => e.ValidationId)
                  .OnDelete(DeleteBehavior.Cascade);
        });
    }
}