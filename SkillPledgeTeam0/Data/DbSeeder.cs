using Microsoft.AspNetCore.Identity;
using Microsoft.EntityFrameworkCore;
using SkillPledgeTeam0.Models;

namespace SkillPledgeTeam0.Data
{
    public static class DbSeeder
    {
        private const string DemoPassword = "Demo!2026";

        public static async Task SeedAsync(
            ApplicationDbContext context,
            UserManager<IdentityUser> userManager)
        {
            await context.Database.MigrateAsync();

            // Runs on every start so existing demo users also get the password
            var firstUser = await EnsureDemoUserAsync(
                userManager,
                "maria.garcia@skillpledge.test");
            var secondUser = await EnsureDemoUserAsync(
                userManager,
                "adam.kovac@skillpledge.test");

            if (await context.Projects.AnyAsync()
                || await context.Skills.AnyAsync()
                || await context.Pledges.AnyAsync())
            {
                return;
            }

            var skills = new[]
            {
                new Skill { Name = "Marketing" },
                new Skill { Name = "Business plan" },
                new Skill { Name = "Graphic design" },
                new Skill { Name = "UX design" },
                new Skill { Name = "Web development" },
                new Skill { Name = "Mobile development" },
                new Skill { Name = "Data analysis" },
                new Skill { Name = "Financial planning" },
                new Skill { Name = "Legal advice" },
                new Skill { Name = "Social media" },
                new Skill { Name = "Photography & video" },
                new Skill { Name = "Copywriting" }
            };
            await context.Skills.AddRangeAsync(skills);
            await context.SaveChangesAsync();

            var skillsByName = skills.ToDictionary(skill => skill.Name);
            var projects = new[]
            {
                new Project
                {
                    Title = "A greener campus garden",
                    Description = "Environmental science students will turn an unused courtyard into a community garden with accessible raised beds, native plants, and a small composting area.",
                    Deadline = DateOnly.FromDateTime(DateTime.UtcNow.AddDays(75)),
                    Status = ProjectStatus.Open,
                    CreatedAt = DateTime.UtcNow.AddDays(-8),
                    OwnerId = firstUser.Id,
                    SkillsNeeded =
                    [
                        skillsByName["Marketing"],
                        skillsByName["Business plan"],
                        skillsByName["Data analysis"]
                    ]
                },
                new Project
                {
                    Title = "Student wellbeing research",
                    Description = "Psychology students will design an anonymous survey and share practical recommendations that help international students find support during their first semester.",
                    Deadline = DateOnly.FromDateTime(DateTime.UtcNow.AddDays(48)),
                    Status = ProjectStatus.InProgress,
                    CreatedAt = DateTime.UtcNow.AddDays(-5),
                    OwnerId = secondUser.Id,
                    SkillsNeeded =
                    [
                        skillsByName["UX design"],
                        skillsByName["Data analysis"],
                        skillsByName["Copywriting"]
                    ]
                },
                new Project
                {
                    Title = "Interfaculty culture festival",
                    Description = "Arts and humanities students will bring campus clubs together for an afternoon of performances, food, and creative workshops.",
                    Deadline = DateOnly.FromDateTime(DateTime.UtcNow.AddDays(35)),
                    Status = ProjectStatus.Open,
                    CreatedAt = DateTime.UtcNow.AddDays(-2),
                    OwnerId = firstUser.Id,
                    SkillsNeeded =
                    [
                        skillsByName["Graphic design"],
                        skillsByName["Social media"],
                        skillsByName["Photography & video"]
                    ]
                },
                new Project
                {
                    Title = "Neighbourhood repair café",
                    Description = "Mechanical engineering students will set up monthly repair sessions where local residents can mend small appliances and learn basic repair skills.",
                    Deadline = DateOnly.FromDateTime(DateTime.UtcNow.AddDays(62)),
                    Status = ProjectStatus.Open,
                    CreatedAt = DateTime.UtcNow.AddDays(-1),
                    OwnerId = secondUser.Id,
                    SkillsNeeded =
                    [
                        skillsByName["Business plan"],
                        skillsByName["Financial planning"],
                        skillsByName["Legal advice"],
                        skillsByName["Web development"]
                    ]
                }
            };
            await context.Projects.AddRangeAsync(projects);
            await context.SaveChangesAsync();

            await context.Pledges.AddRangeAsync(
                new Pledge
                {
                    ProjectId = projects[0].Id,
                    UserId = secondUser.Id,
                    SkillId = skillsByName["Data analysis"].Id,
                    Hours = 8,
                    Message = "I can help estimate the garden's water needs and track the first growing season.",
                    CreatedAt = DateTime.UtcNow.AddDays(-3)
                },
                new Pledge
                {
                    ProjectId = projects[2].Id,
                    UserId = firstUser.Id,
                    SkillId = skillsByName["Graphic design"].Id,
                    Hours = 6,
                    Message = "Happy to create a poster and a set of social media graphics for the festival.",
                    CreatedAt = DateTime.UtcNow.AddDays(-1)
                });
            await context.SaveChangesAsync();
        }

        private static async Task<IdentityUser> EnsureDemoUserAsync(
            UserManager<IdentityUser> userManager,
            string email)
        {
            var user = await userManager.FindByNameAsync(email);
            if (user is null)
            {
                user = new IdentityUser
                {
                    UserName = email,
                    Email = email
                };
                var createResult = await userManager.CreateAsync(user, DemoPassword);
                EnsureSucceeded(createResult, $"Could not create demo user '{email}'.");
                return user;
            }

            if (!await userManager.HasPasswordAsync(user))
            {
                var passwordResult = await userManager.AddPasswordAsync(user, DemoPassword);
                EnsureSucceeded(passwordResult, $"Could not set a password for demo user '{email}'.");
            }

            return user;
        }

        private static void EnsureSucceeded(IdentityResult result, string message)
        {
            if (!result.Succeeded)
            {
                var errors = string.Join("; ", result.Errors.Select(error => error.Description));
                throw new InvalidOperationException($"{message} {errors}");
            }
        }
    }
}
