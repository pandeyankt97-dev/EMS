namespace EMS.Core.DTOs;

using EMS.Core;

public record ResignationCreateDto(DateOnly ProposedLastWorkingDay, string? Reason);
public record ResignationDecisionDto(RequestStatus Status, string? Remarks);
public record ResignationDto(int Id, int EmployeeId, string EmployeeName, DateOnly ProposedLastWorkingDay, string? Reason, RequestStatus Status, DateTime CreatedAtUtc);
