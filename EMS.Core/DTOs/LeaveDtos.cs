namespace EMS.Core.DTOs;

using EMS.Core;

public record LeaveApplyDto(LeaveType LeaveType, DateOnly FromDate, DateOnly ToDate, string? Reason, int? EmployeeId);
public record LeaveDecisionDto(RequestStatus Status, string? Remarks);
public record LeaveDto(int Id, int EmployeeId, string EmployeeName, LeaveType LeaveType, DateOnly FromDate, DateOnly ToDate, RequestStatus Status, DateTime CreatedAtUtc);
