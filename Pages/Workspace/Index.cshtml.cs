using System.ComponentModel.DataAnnotations;
using GBNews_PRJ1.Data;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.RazorPages;
using Microsoft.EntityFrameworkCore;

namespace GBNews_PRJ1.Pages.Workspace;

[Authorize]
public class IndexModel : PageModel
{
    private readonly ApplicationDbContext _db;
    private readonly UserManager<ApplicationUser> _users;

    public IndexModel(ApplicationDbContext db, UserManager<ApplicationUser> users)
    {
        _db = db;
        _users = users;
    }

    [BindProperty]
    public WorkspaceInput Input { get; set; } = new();

    public List<DprmWorkspace> Workspaces { get; private set; } = [];
    public DprmWorkspace? ActiveWorkspace { get; private set; }

    public async Task<IActionResult> OnGetAsync(int? workspaceId)
    {
        var user = await _users.GetUserAsync(User);
        if (user is null) return Challenge();

        Workspaces = await _db.DprmWorkspaces
            .Where(x => x.UserId == user.Id)
            .OrderByDescending(x => x.CreatedAt)
            .ToListAsync();

        if (workspaceId.HasValue)
        {
            ActiveWorkspace = Workspaces.FirstOrDefault(x => x.Id == workspaceId.Value);
        }

        if (ActiveWorkspace is null)
        {
            ActiveWorkspace = Workspaces.FirstOrDefault();
        }

        if (ActiveWorkspace is not null)
        {
            Response.Cookies.Append("DprmWorkspaceId", ActiveWorkspace.Id.ToString(), new CookieOptions
            {
                HttpOnly = true,
                IsEssential = true,
                SameSite = SameSiteMode.Strict
            });
        }

        return Page();
    }

    public async Task<IActionResult> OnPostCreateAsync()
    {
        if (string.IsNullOrWhiteSpace(Input.Name))
        {
            TempData["DprmStatus"] = "Enter a workspace name.";
            return RedirectToPage();
        }

        var name = Input.Name.Trim().ToUpperInvariant();
        if (name.Length is < 4 or > 15 || name.Any(c => !char.IsLetterOrDigit(c) && c is not '_' and not '-'))
        {
            TempData["DprmStatus"] = "Use 4-15 characters: letters, digits, '-' or '_'.";
            return RedirectToPage();
        }

        var user = await _users.GetUserAsync(User);
        if (user is null) return Challenge();

        var exists = await _db.DprmWorkspaces.AnyAsync(x => x.UserId == user.Id && x.Name == name);
        if (exists)
        {
            TempData["DprmStatus"] = "A workspace with this name already exists.";
            return RedirectToPage();
        }

        var workspace = new DprmWorkspace { Name = name, UserId = user.Id };
        _db.DprmWorkspaces.Add(workspace);
        await _db.SaveChangesAsync();
        return RedirectToPage(new { workspaceId = workspace.Id });
    }

    public async Task<IActionResult> OnPostDeleteAsync(int id)
    {
        var user = await _users.GetUserAsync(User);
        if (user is null) return Challenge();

        var workspace = await _db.DprmWorkspaces.FirstOrDefaultAsync(x => x.Id == id && x.UserId == user.Id);
        if (workspace is not null)
        {
            _db.DprmWorkspaces.Remove(workspace);
            await _db.SaveChangesAsync();
        }

        return RedirectToPage();
    }

    public class WorkspaceInput
    {
        [StringLength(15)]
        public string Name { get; set; } = string.Empty;
    }
}
