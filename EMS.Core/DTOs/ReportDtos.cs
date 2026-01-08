namespace EMS.Core.DTOs;

public record DashboardKpiDto(int TotalEmployees, int ActiveEmployees, int PendingLeaves, int PendingResignations, int OpenTickets);
public record DeptHeadcountDto(string Department, int Count);
public record AttendanceSummaryDto(int Year, int Month, int PresentDays, int AbsentDays, int LeaveDays);
public record PayrollSummaryDto(int Year, int Month, decimal TotalNetPay);
