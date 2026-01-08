namespace EMS.Core.DTOs;

using EMS.Core;

public record AttendanceMarkDto(
    DateOnly Date,
    int Status,          // 1..4 from frontend
    string? CheckIn,     // "09:30:00"
    string? CheckOut,    // "18:00:00"
    string? Remarks, int? EmployeeId = null);

public record AttendanceDto(
    int Id,
    int EmployeeId,
    string EmployeeName,
    DateOnly Date,
    AttendanceStatus Status,
    TimeOnly? CheckIn,
    TimeOnly? CheckOut,
    string? Remarks
);