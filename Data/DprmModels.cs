using System.ComponentModel.DataAnnotations;

namespace GBNews_PRJ1.Data;

public class DprmWorkspace
{
    public int Id { get; set; }

    [Required]
    [MaxLength(15)]
    public string Name { get; set; } = string.Empty;

    [Required]
    public string UserId { get; set; } = string.Empty;

    public bool AcquisitionCompleted { get; set; }
    public bool TransformationCompleted { get; set; }
    public DateTime CreatedAt { get; set; } = DateTime.UtcNow;

    public ICollection<DprmApiRequest> Requests { get; set; } = new List<DprmApiRequest>();
    public ICollection<DprmAcquisitionResult> Results { get; set; } = new List<DprmAcquisitionResult>();
}

public class DprmApiRequest
{
    public int Id { get; set; }

    [Required]
    [MaxLength(25)]
    public string Name { get; set; } = string.Empty;

    [Required]
    [Url]
    [MaxLength(2048)]
    public string Url { get; set; } = string.Empty;

    [MaxLength(20)]
    public string Method { get; set; } = "GET";

    [MaxLength(2000)]
    public string Headers { get; set; } = string.Empty;

    [MaxLength(2000)]
    public string Query { get; set; } = string.Empty;

    [MaxLength(500)]
    public string Description { get; set; } = string.Empty;

    [MaxLength(500)]
    public string ValidKey { get; set; } = string.Empty;

    [MaxLength(500)]
    public string StartKey { get; set; } = string.Empty;

    [MaxLength(500)]
    public string EndKey { get; set; } = string.Empty;

    public int WorkspaceId { get; set; }
    public DprmWorkspace? Workspace { get; set; }
}

public class DprmAcquisitionResult
{
    public int Id { get; set; }
    public int WorkspaceId { get; set; }
    public DprmWorkspace? Workspace { get; set; }

    public int RequestId { get; set; }
    [MaxLength(25)]
    public string RequestName { get; set; } = string.Empty;

    public int StatusCode { get; set; }
    public string Content { get; set; } = "{}";
    public string TransformedContent { get; set; } = "{}";
    public DateTime ExecutedAt { get; set; } = DateTime.UtcNow;
}

public class DprmTransformationDataSet
{
    public int Id { get; set; }

    [Required]
    [MaxLength(100)]
    public string Name { get; set; } = string.Empty;

    [Required]
    public string Content { get; set; } = "{}";

    [Required]
    public string SourceResultIds { get; set; } = string.Empty;

    public int WorkspaceId { get; set; }
    public DprmWorkspace? Workspace { get; set; }
    public DateTime CreatedAt { get; set; } = DateTime.UtcNow;
}
