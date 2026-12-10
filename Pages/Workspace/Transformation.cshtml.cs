using System.Text.Json;
using GBNews_PRJ1.Data;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.RazorPages;
using Microsoft.EntityFrameworkCore;

namespace GBNews_PRJ1.Pages.Workspace;

[Authorize]
public class TransformationModel : PageModel
{
    private readonly ApplicationDbContext _db;
    private readonly UserManager<ApplicationUser> _users;

    public TransformationModel(ApplicationDbContext db, UserManager<ApplicationUser> users)
    {
        _db = db;
        _users = users;
    }

    [BindProperty(SupportsGet = true)]
    public int WorkspaceId { get; set; }

    [BindProperty]
    public string JsonInput { get; set; } = "{}";

    [BindProperty]
    public string FieldName { get; set; } = string.Empty;

    [BindProperty]
    public string FieldValue { get; set; } = string.Empty;

    public DprmWorkspace? Workspace { get; private set; }
    public DprmAcquisitionResult? Result { get; private set; }
    public List<DprmAcquisitionResult> Results { get; private set; } = [];
    public List<string> Columns { get; private set; } = [];
    public List<Dictionary<string, string>> Rows { get; private set; } = [];
    public string Status { get; private set; } = string.Empty;

    public async Task<IActionResult> OnGetAsync(int? resultId)
    {
        var user = await _users.GetUserAsync(User);
        if (user is null) return Challenge();

        if (WorkspaceId == 0 && Request.Cookies.TryGetValue("DprmWorkspaceId", out var cookieId))
        {
            WorkspaceId = int.TryParse(cookieId, out var parsedId) ? parsedId : 0;
        }

        Workspace = await _db.DprmWorkspaces
            .FirstOrDefaultAsync(x => x.Id == WorkspaceId && x.UserId == user.Id);
        if (Workspace is null) return RedirectToPage("/Workspace/Index");

        Results = await _db.DprmAcquisitionResults
            .Where(x => x.WorkspaceId == WorkspaceId)
            .OrderByDescending(x => x.ExecutedAt)
            .ToListAsync();
        Result = resultId.HasValue
            ? Results.FirstOrDefault(x => x.Id == resultId.Value)
            : Results.FirstOrDefault();
        if (Result is not null)
        {
            JsonInput = Result.TransformedContent;
            BuildPreview(JsonInput);
        }

        return Page();
    }

    public async Task<IActionResult> OnPostFilterAsync(int resultId)
    {
        return await ApplyAsync(resultId, "filter");
    }

    public async Task<IActionResult> OnPostCompactAsync(int resultId)
    {
        return await ApplyAsync(resultId, "compact");
    }

    private async Task<IActionResult> ApplyAsync(int resultId, string action)
    {
        var user = await _users.GetUserAsync(User);
        if (user is null) return Challenge();

        var result = await _db.DprmAcquisitionResults
            .Include(x => x.Workspace)
            .FirstOrDefaultAsync(x => x.Id == resultId &&
                                      x.Workspace != null &&
                                      x.Workspace.UserId == user.Id);
        if (result is null) return RedirectToPage(new { workspaceId = WorkspaceId });

        try
        {
            using var document = JsonDocument.Parse(JsonInput);
            var root = document.RootElement;

            if (action == "filter" &&
                !string.IsNullOrWhiteSpace(FieldName) &&
                root.ValueKind == JsonValueKind.Array)
            {
                var filtered = new List<JsonElement>();
                foreach (var item in root.EnumerateArray())
                {
                    if (item.ValueKind == JsonValueKind.Object &&
                        item.TryGetProperty(FieldName, out var value) &&
                        value.ToString().Contains(FieldValue, StringComparison.OrdinalIgnoreCase))
                    {
                        filtered.Add(item);
                    }
                }
                JsonInput = JsonSerializer.Serialize(filtered);
                Status = $"Filtered rows by {FieldName}.";
            }
            else
            {
                JsonInput = JsonSerializer.Serialize(root.Clone());
                Status = "JSON normalized.";
            }

            result.TransformedContent = JsonInput;
            result.Workspace!.TransformationCompleted = true;
            await _db.SaveChangesAsync();
        }
        catch (JsonException)
        {
            Status = "The acquired response is not valid JSON.";
        }

        return RedirectToPage(new { workspaceId = WorkspaceId, resultId });
    }

    private void BuildPreview(string json)
    {
        try
        {
            using var document = JsonDocument.Parse(json);
            var root = document.RootElement;
            var array = root.ValueKind == JsonValueKind.Array
                ? root
                : root.EnumerateObject().Select(x => x.Value).FirstOrDefault(x => x.ValueKind == JsonValueKind.Array);

            if (array.ValueKind != JsonValueKind.Array) return;

            foreach (var item in array.EnumerateArray())
            {
                if (item.ValueKind != JsonValueKind.Object) continue;
                var row = new Dictionary<string, string>();
                foreach (var property in item.EnumerateObject())
                {
                    if (!Columns.Contains(property.Name)) Columns.Add(property.Name);
                    row[property.Name] = property.Value.ToString();
                }
                Rows.Add(row);
                if (Rows.Count >= 100) break;
            }
        }
        catch
        {
            Columns = [];
            Rows = [];
        }
    }
}
