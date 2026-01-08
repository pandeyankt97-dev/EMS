namespace EMS.Core.DTOs;

public record FeedbackCommentDto(
    int Id,
    int TicketId,
    string Message,
    DateTime CreatedAtUtc,
    string? CreatedByName,
    string? CreatedByRole
);

public class FeedbackCommentCreateDto
{
    public string Message { get; set; } = "";
}
