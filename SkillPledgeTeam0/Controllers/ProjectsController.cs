using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.Rendering;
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
                .Where(project => project.Status == ProjectStatus.Open)
                .Include(project => project.Owner)
                .Include(project => project.SkillsNeeded)
                .Include(project => project.Pledges)
                .OrderByDescending(project => project.CreatedAt)
                .ToListAsync();

            return View(projects);
        }

        [Authorize]
        public async Task<IActionResult> Create()
        {
            var viewModel = new ProjectFormViewModel
            {
                AvailableSkills = await GetAvailableSkillsAsync()
            };

            return View(viewModel);
        }

        [HttpPost]
        [Authorize]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> Create(ProjectFormViewModel viewModel)
        {
            if (viewModel.Deadline.HasValue
                && DateOnly.FromDateTime(viewModel.Deadline.Value) <= DateOnly.FromDateTime(DateTime.Today))
            {
                ModelState.AddModelError(nameof(viewModel.Deadline), "The deadline must be in the future");
            }

            var selectedSkillIds = viewModel.SelectedSkillIds.Distinct().ToList();
            if (selectedSkillIds.Count == 0)
            {
                ModelState.AddModelError(nameof(viewModel.SelectedSkillIds), "Choose at least one skill");
            }

            var selectedSkills = selectedSkillIds.Count == 0
                ? new List<Skill>()
                : await context.Skills
                    .Where(skill => selectedSkillIds.Contains(skill.Id))
                    .ToListAsync();

            if (selectedSkills.Count != selectedSkillIds.Count)
            {
                ModelState.AddModelError(nameof(viewModel.SelectedSkillIds), "Select valid skills");
            }

            if (!ModelState.IsValid)
            {
                viewModel.AvailableSkills = await GetAvailableSkillsAsync();
                return View(viewModel);
            }

            var ownerId = userManager.GetUserId(User);
            if (ownerId is null)
            {
                return Challenge();
            }

            var project = new Project
            {
                Title = viewModel.Title,
                Description = viewModel.Description,
                Deadline = DateOnly.FromDateTime(viewModel.Deadline!.Value),
                Status = ProjectStatus.Open,
                OwnerId = ownerId,
                SkillsNeeded = selectedSkills
            };

            context.Projects.Add(project);
            await context.SaveChangesAsync();

            return RedirectToAction(nameof(Details), new { id = project.Id });
        }

        [Authorize]
        public async Task<IActionResult> Edit(int id)
        {
            var project = await context.Projects
                .AsNoTracking()
                .Include(project => project.SkillsNeeded)
                .FirstOrDefaultAsync(project => project.Id == id);

            if (project is null)
            {
                return NotFound();
            }

            if (!IsOwner(project))
            {
                return Forbid();
            }

            var viewModel = new ProjectFormViewModel
            {
                Id = project.Id,
                Title = project.Title,
                Description = project.Description,
                Deadline = project.Deadline.ToDateTime(TimeOnly.MinValue),
                Status = project.Status,
                SelectedSkillIds = project.SkillsNeeded.Select(skill => skill.Id).ToList(),
                AvailableSkills = await GetAvailableSkillsAsync()
            };

            return View(viewModel);
        }

        [HttpPost]
        [Authorize]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> Edit(int id, ProjectFormViewModel viewModel)
        {
            if (id != viewModel.Id)
            {
                return BadRequest();
            }

            var project = await context.Projects
                .Include(project => project.SkillsNeeded)
                .FirstOrDefaultAsync(project => project.Id == id);

            if (project is null)
            {
                return NotFound();
            }

            if (!IsOwner(project))
            {
                return Forbid();
            }

            if (viewModel.Deadline.HasValue
                && DateOnly.FromDateTime(viewModel.Deadline.Value) != project.Deadline
                && DateOnly.FromDateTime(viewModel.Deadline.Value) <= DateOnly.FromDateTime(DateTime.Today))
            {
                ModelState.AddModelError(nameof(viewModel.Deadline), "A changed deadline must be in the future");
            }

            if (!Enum.IsDefined(viewModel.Status))
            {
                ModelState.AddModelError(nameof(viewModel.Status), "Select a valid status");
            }

            var selectedSkillIds = (viewModel.SelectedSkillIds ?? []).Distinct().ToList();
            if (selectedSkillIds.Count == 0)
            {
                ModelState.AddModelError(nameof(viewModel.SelectedSkillIds), "Choose at least one skill");
            }

            var selectedSkills = selectedSkillIds.Count == 0
                ? new List<Skill>()
                : await context.Skills
                    .Where(skill => selectedSkillIds.Contains(skill.Id))
                    .ToListAsync();

            if (selectedSkills.Count != selectedSkillIds.Count)
            {
                ModelState.AddModelError(nameof(viewModel.SelectedSkillIds), "Select valid skills");
            }

            if (!ModelState.IsValid)
            {
                viewModel.SelectedSkillIds = selectedSkillIds;
                viewModel.AvailableSkills = await GetAvailableSkillsAsync();
                return View(viewModel);
            }

            project.Title = viewModel.Title;
            project.Description = viewModel.Description;
            project.Deadline = DateOnly.FromDateTime(viewModel.Deadline!.Value);
            project.Status = viewModel.Status;
            project.SkillsNeeded.Clear();
            project.SkillsNeeded.AddRange(selectedSkills);

            await context.SaveChangesAsync();

            return RedirectToAction(nameof(Details), new { id = project.Id });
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
            ViewData["IsOwner"] = IsOwner(project);
            return View(project);
        }

        private bool IsOwner(Project project)
        {
            return project.OwnerId == userManager.GetUserId(User);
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

        private async Task<List<SelectListItem>> GetAvailableSkillsAsync()
        {
            return await context.Skills
                .AsNoTracking()
                .OrderBy(skill => skill.Name)
                .Select(skill => new SelectListItem
                {
                    Value = skill.Id.ToString(),
                    Text = skill.Name
                })
                .ToListAsync();
        }
    }
}
