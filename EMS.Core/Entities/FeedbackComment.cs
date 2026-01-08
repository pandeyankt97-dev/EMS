namespace EMS.Core.Entities;

public class FeedbackComment
{
    public int Id { get; set; }

    public int TicketId { get; set; }
    public FeedbackTicket? Ticket { get; set; }

    public string Message { get; set; } = "";

    public string? CreatedByUserId { get; set; }
    public string? CreatedByRole { get; set; }
    public string? CreatedByName { get; set; }

    public DateTime CreatedAtUtc { get; set; } = DateTime.UtcNow;
}
