namespace EMS.Core.Entities;

public class AuditLog
{
    public long Id { get; set; }
    public required string Action { get; set; } // INSERT/UPDATE/DELETE
    public required string Entity { get; set; } // table/entity name
    public string? EntityId { get; set; }

    public string? UserId { get; set; }
    public string? UserEmail { get; set; }

    public DateTime TimestampUtc { get; set; } = DateTime.UtcNow;
    public string? DetailsJson { get; set; }
}
