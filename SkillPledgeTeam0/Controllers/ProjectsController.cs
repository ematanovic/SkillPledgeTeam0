using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using SkillPledgeTeam0.Data;
using SkillPledgeTeam0.Models;
using SkillPledgeTeam0.ViewModels;

namespace SkillPledgeTeam0.Controllers
{
    public class ProjectsController(
        ApplicationDbContext context,
        UserManager<IdentityUser> userManager) : Controller
    {
        public async Task<IActionResult> Index()
        {
            var projects = await context.Projects
                .AsNoTracking()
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

            ViewData["CurrentUserId"] = userManager.GetUserId(User);
            return View(project);
        }

        [Authorize]
        public async Task<IActionResult> Delete(int id)
        {
            var project = await context.Projects
                .AsNoTracking()
                .Include(project => project.Pledges)
                .FirstOrDefaultAsync(project => project.Id == id);

            if (project is null)
            {
                return NotFound();
            }

            var currentUserId = userManager.GetUserId(User);
            if (currentUserId is null || project.OwnerId != currentUserId)
            {
                return Forbid();
            }

            return View(new ProjectDeleteViewModel
            {
                Id = project.Id,
                Title = project.Title,
                PledgeCount = project.Pledges.Count
            });
        }

        [Authorize]
        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> DeleteConfirmed(int id)
        {
            var project = await context.Projects
                .FirstOrDefaultAsync(project => project.Id == id);

            if (project is null)
            {
                return NotFound();
            }

            var currentUserId = userManager.GetUserId(User);
            if (currentUserId is null || project.OwnerId != currentUserId)
            {
                return Forbid();
            }

            context.Projects.Remove(project);
            await context.SaveChangesAsync();

            return RedirectToAction(nameof(Index));
        }
    }
}
