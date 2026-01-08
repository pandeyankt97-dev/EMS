namespace EMS.Core.Entities;

public class FeedbackTicket
{
    public int Id { get; set; }

    public int EmployeeId { get; set; }
    public Employee? Employee { get; set; }

    public string Subject { get; set; } = "";
    public string Message { get; set; } = "";

    // ? NEW: Priority (1=Low, 2=Medium, 3=High)
    public int Priority { get; set; } = 2;

    public RequestStatus Status { get; set; } = RequestStatus.Pending;

    // Existing fields
    public string? Response { get; set; }
    public string? RespondedByUserId { get; set; }
    public DateTime? RespondedAtUtc { get; set; }

    public DateTime CreatedAtUtc { get; set; } = DateTime.UtcNow;

    // ? NEW: Navigation
    public ICollection<FeedbackComment> Comments { get; set; } = new List<FeedbackComment>();
}
