namespace EMS.Core.DTOs;

using EMS.Core;

public record FeedbackCreateDto(string Subject, string Message, int Priority=2);
public record FeedbackRespondDto(RequestStatus Status, string? Response);
public record FeedbackDto(
    int Id,
    int EmployeeId,
    string EmployeeName,
    string Subject,
    string Message,
    RequestStatus Status,
    int Priority,                 // ? NEW
    string? Response,
    DateTime CreatedAtUtc
);