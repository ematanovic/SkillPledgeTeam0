using Microsoft.AspNetCore.Identity.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore;
using SkillPledgeTeam0.Models;

namespace SkillPledgeTeam0.Data
{
    public class ApplicationDbContext(DbContextOptions<ApplicationDbContext> options) : IdentityDbContext(options)
    {
        public DbSet<Project> Projects => Set<Project>();

        public DbSet<Skill> Skills => Set<Skill>();

        public DbSet<Pledge> Pledges => Set<Pledge>();

        protected override void OnModelCreating(ModelBuilder builder)
        {
            base.OnModelCreating(builder);

            builder.Entity<Project>()
                .Property(project => project.Status)
                .HasConversion<string>();

            builder.Entity<Project>()
                .Property(project => project.Deadline)
                .HasColumnType("date");

            builder.Entity<Project>()
                .HasOne(project => project.Owner)
                .WithMany()
                .HasForeignKey(project => project.OwnerId)
                .OnDelete(DeleteBehavior.Restrict);

            builder.Entity<Project>()
                .HasMany(project => project.SkillsNeeded)
                .WithMany(skill => skill.Projects)
                .UsingEntity<Dictionary<string, object>>(
                    "ProjectSkills",
                    right => right.HasOne<Skill>()
                        .WithMany()
                        .HasForeignKey("SkillId")
                        .OnDelete(DeleteBehavior.Restrict),
                    left => left.HasOne<Project>()
                        .WithMany()
                        .HasForeignKey("ProjectId")
                        .OnDelete(DeleteBehavior.Cascade));

            builder.Entity<Skill>()
                .HasIndex(skill => skill.Name)
                .IsUnique();

            builder.Entity<Pledge>()
                .HasOne(pledge => pledge.Project)
                .WithMany(project => project.Pledges)
                .HasForeignKey(pledge => pledge.ProjectId)
                .OnDelete(DeleteBehavior.Cascade);

            builder.Entity<Pledge>()
                .HasOne(pledge => pledge.User)
                .WithMany()
                .HasForeignKey(pledge => pledge.UserId)
                .OnDelete(DeleteBehavior.Restrict);

            builder.Entity<Pledge>()
                .HasOne(pledge => pledge.Skill)
                .WithMany()
                .HasForeignKey(pledge => pledge.SkillId)
                .OnDelete(DeleteBehavior.Restrict);

            builder.Entity<Pledge>()
                .ToTable(table => table.HasCheckConstraint(
                    "CK_Pledges_Hours_Range",
                    "[Hours] >= 1 AND [Hours] <= 200"));
        }
    }
}
