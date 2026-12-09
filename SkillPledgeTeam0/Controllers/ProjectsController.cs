using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using SkillPledgeTeam0.Data;
using SkillPledgeTeam0.Models;

namespace SkillPledgeTeam0.Controllers
{
    public class ProjectsController(ApplicationDbContext context) : Controller
    {
        public async Task<IActionResult> Index()
        {
            var projects = await context.Projects
                .AsNoTracking()
                .Where(project => project.Status == ProjectStatus.Open)
                .AsSplitQuery()
                .Include(project => project.Owner)
                .Include(project => project.SkillsNeeded)
                .Include(project => project.Pledges)
                .OrderByDescending(project => project.CreatedAt)
                .ToListAsync();

            return View(projects);
        }

        public async Task<IActionResult> Details(int id)
        {
            var project = await context.Projects
                .AsNoTracking()
                .AsSplitQuery()
                .Include(project => project.Owner)
                .Include(project => project.SkillsNeeded)
                .Include(project => project.Pledges)
                    .ThenInclude(pledge => pledge.Skill)
                .Include(project => project.Pledges)
                    .ThenInclude(pledge => pledge.User)
                .FirstOrDefaultAsync(project => project.Id == id);

            if (project is null)
            {
                return NotFound();
            }

            return View(project);
        }
    }
}
