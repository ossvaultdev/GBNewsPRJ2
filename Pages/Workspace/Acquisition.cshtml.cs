using System.ComponentModel.DataAnnotations;
using GBNews_PRJ1.Data;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.RazorPages;
using Microsoft.EntityFrameworkCore;

namespace GBNews_PRJ1.Pages.Workspace;

[Authorize]
public class AcquisitionModel : PageModel
{
    private readonly ApplicationDbContext _db;
    private readonly UserManager<ApplicationUser> _users;
    private readonly IHttpClientFactory _httpClientFactory;

    public AcquisitionModel(
        ApplicationDbContext db,
        UserManager<ApplicationUser> users,
        IHttpClientFactory httpClientFactory)
    {
        _db = db;
        _users = users;
        _httpClientFactory = httpClientFactory;
    }

    [BindProperty(SupportsGet = true)]
    public int WorkspaceId { get; set; }

    [BindProperty]
    public ApiRequestInput Input { get; set; } = new();

    public DprmWorkspace? Workspace { get; private set; }
    public List<DprmApiRequest> Requests { get; private set; } = [];
    public List<DprmAcquisitionResult> Results { get; private set; } = [];
    public string? Status { get; private set; }

    public async Task<IActionResult> OnGetAsync()
    {
        return await LoadAsync();
    }

    private async Task<IActionResult> LoadAsync()
    {
        var user = await _users.GetUserAsync(User);
        if (user is null) return Challenge();

        if (WorkspaceId == 0 && Request.Cookies.TryGetValue("DprmWorkspaceId", out var cookieId))
        {
            int.TryParse(cookieId, out var parsedId);
            WorkspaceId = parsedId;
        }

        Workspace = await _db.DprmWorkspaces
            .FirstOrDefaultAsync(x => x.Id == WorkspaceId && x.UserId == user.Id);
        if (Workspace is null) return RedirectToPage("/Workspace/Index");

        Requests = await _db.DprmApiRequests
            .Where(x => x.WorkspaceId == Workspace.Id)
            .OrderBy(x => x.Id)
            .ToListAsync();
        Results = await _db.DprmAcquisitionResults
            .Where(x => x.WorkspaceId == Workspace.Id)
            .OrderByDescending(x => x.ExecutedAt)
            .Take(20)
            .ToListAsync();

        return Page();
    }

    public async Task<IActionResult> OnPostSaveAsync(int? id)
    {
        if (!ModelState.IsValid)
        {
            Status = string.Join(" ", ModelState.Values
                .SelectMany(value => value.Errors)
                .Select(error => string.IsNullOrWhiteSpace(error.ErrorMessage)
                    ? "One or more request fields are invalid."
                    : error.ErrorMessage));
            return await LoadAsync();
        }

        var user = await _users.GetUserAsync(User);
        if (user is null) return Challenge();

        Workspace = await _db.DprmWorkspaces
            .FirstOrDefaultAsync(x => x.Id == WorkspaceId && x.UserId == user.Id);
        if (Workspace is null) return RedirectToPage("/Workspace/Index");

        if (!Uri.TryCreate(Input.Url, UriKind.Absolute, out var uri) ||
            (uri.Scheme != Uri.UriSchemeHttp && uri.Scheme != Uri.UriSchemeHttps))
        {
            Status = "Only absolute HTTP(S) URLs are allowed.";
            TempData["DprmStatus"] = Status;
            return await LoadAsync();
        }

        DprmApiRequest request;
        if (id.HasValue && id.Value > 0)
        {
            request = await _db.DprmApiRequests
                .FirstAsync(x => x.Id == id.Value && x.WorkspaceId == Workspace.Id);
        }
        else
        {
            request = new DprmApiRequest { WorkspaceId = Workspace.Id };
            _db.DprmApiRequests.Add(request);
        }

        request.Name = Input.Name.Trim();
        request.Url = Input.Url.Trim();
        request.Method = Input.Method.Trim().ToUpperInvariant();
        request.Headers = Input.Headers?.Trim() ?? string.Empty;
        request.Query = Input.Query?.Trim() ?? string.Empty;
        request.Description = Input.Description?.Trim() ?? string.Empty;
        request.ValidKey = Input.ValidKey?.Trim() ?? string.Empty;
        request.StartKey = Input.StartKey?.Trim() ?? string.Empty;
        request.EndKey = Input.EndKey?.Trim() ?? string.Empty;

        await _db.SaveChangesAsync();
        return RedirectToPage(new { workspaceId = WorkspaceId });
    }

    public async Task<IActionResult> OnPostDeleteAsync(int id)
    {
        var user = await _users.GetUserAsync(User);
        if (user is null) return Challenge();

        var request = await _db.DprmApiRequests
            .Include(x => x.Workspace)
            .FirstOrDefaultAsync(x => x.Id == id && x.Workspace!.UserId == user.Id);
        if (request is not null)
        {
            _db.DprmApiRequests.Remove(request);
            await _db.SaveChangesAsync();
        }

        return RedirectToPage(new { workspaceId = WorkspaceId });
    }

    public async Task<IActionResult> OnPostExecuteAllAsync()
    {
        var user = await _users.GetUserAsync(User);
        if (user is null) return Challenge();

        var workspace = await _db.DprmWorkspaces
            .FirstOrDefaultAsync(x => x.Id == WorkspaceId && x.UserId == user.Id);
        if (workspace is null) return RedirectToPage("/Workspace/Index");

        var requests = await _db.DprmApiRequests
            .Where(x => x.WorkspaceId == workspace.Id)
            .ToListAsync();
        if (requests.Count == 0)
        {
            TempData["DprmStatus"] = "Add at least one API request before executing all.";
            return RedirectToPage(new { workspaceId = WorkspaceId });
        }

        var successCount = 0;
        foreach (var request in requests)
        {
            try
            {
                var client = _httpClientFactory.CreateClient();
                client.Timeout = TimeSpan.FromSeconds(30);
                await ExecuteRequestAsync(client, request);
                successCount++;
            }
            catch (Exception ex)
            {
                TempData["DprmStatus"] = $"One or more requests failed. Last error: {ex.Message}";
            }
        }

        workspace.AcquisitionCompleted = successCount > 0;
        await _db.SaveChangesAsync();
        if (successCount > 0)
        {
            TempData["DprmStatus"] = $"{successCount} API request(s) executed.";
        }

        return RedirectToPage(new { workspaceId = WorkspaceId });
    }

    public async Task<IActionResult> OnPostExecuteAsync(int id)
    {
        var user = await _users.GetUserAsync(User);
        if (user is null) return Challenge();

        var request = await _db.DprmApiRequests
            .Include(x => x.Workspace)
            .FirstOrDefaultAsync(x => x.Id == id && x.Workspace!.UserId == user.Id);
        if (request is null) return RedirectToPage(new { workspaceId = WorkspaceId });

        try
        {
            var client = _httpClientFactory.CreateClient();
            client.Timeout = TimeSpan.FromSeconds(30);
            var statusCode = await ExecuteRequestAsync(client, request);
            TempData["DprmStatus"] = $"Request executed: HTTP {statusCode}.";
        }
        catch (Exception ex)
        {
            TempData["DprmStatus"] = $"Execution failed: {ex.Message}";
        }

        return RedirectToPage(new { workspaceId = WorkspaceId });
    }

    private async Task<int> ExecuteRequestAsync(HttpClient client, DprmApiRequest request)
    {
        var targetUrl = request.Url;
        if (!string.IsNullOrWhiteSpace(request.Query))
        {
            var uri = new UriBuilder(request.Url);
            var existingQuery = uri.Query.TrimStart('?');
            var query = request.Query.Trim().TrimStart('?');
            uri.Query = string.IsNullOrEmpty(existingQuery)
                ? query
                : $"{existingQuery}&{query}";
            targetUrl = uri.Uri.AbsoluteUri;
        }

        using var message = new HttpRequestMessage(new HttpMethod(request.Method), targetUrl);
        foreach (var line in request.Headers.Split('\n', StringSplitOptions.RemoveEmptyEntries))
        {
            var separator = line.IndexOf(':');
            if (separator <= 0) continue;

            var name = line[..separator].Trim();
            var value = line[(separator + 1)..].Trim();
            if (!message.Headers.TryAddWithoutValidation(name, value))
            {
                message.Content ??= new StringContent(string.Empty);
                message.Content.Headers.TryAddWithoutValidation(name, value);
            }
        }

        using var response = await client.SendAsync(message);
        var content = await response.Content.ReadAsStringAsync();
        if (content.Length > 2_000_000)
        {
            throw new InvalidOperationException("The response exceeds the 2 MB storage limit.");
        }

        _db.DprmAcquisitionResults.Add(new DprmAcquisitionResult
        {
            WorkspaceId = request.WorkspaceId,
            RequestId = request.Id,
            RequestName = request.Name,
            StatusCode = (int)response.StatusCode,
            Content = content,
            TransformedContent = content
        });

        if (request.Workspace is not null)
        {
            request.Workspace.AcquisitionCompleted = true;
        }
        else
        {
            var workspace = await _db.DprmWorkspaces.FindAsync(request.WorkspaceId);
            if (workspace is not null) workspace.AcquisitionCompleted = true;
        }

        await _db.SaveChangesAsync();
        return (int)response.StatusCode;
    }

    public class ApiRequestInput
    {
        [Required, StringLength(25, MinimumLength = 4)]
        public string Name { get; set; } = string.Empty;

        [Required, Url, StringLength(2048)]
        public string Url { get; set; } = string.Empty;

        [Required, StringLength(20)]
        public string Method { get; set; } = "GET";

        [StringLength(2000)]
        public string? Headers { get; set; } = string.Empty;

        [StringLength(2000)]
        public string? Query { get; set; } = string.Empty;

        [StringLength(500)]
        public string? Description { get; set; } = string.Empty;

        [StringLength(500)]
        public string? ValidKey { get; set; } = string.Empty;

        [StringLength(500)]
        public string? StartKey { get; set; } = string.Empty;

        [StringLength(500)]
        public string? EndKey { get; set; } = string.Empty;
    }
}
