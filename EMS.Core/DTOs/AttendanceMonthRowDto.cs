namespace EMS.Core.DTOs;

public record AttendanceMonthRowDto(
    int Id,
    int EmployeeId,
    string EmployeeCode,
    string EmployeeName,
    DateOnly Date,
    AttendanceStatus Status,
    TimeOnly? CheckIn,
    TimeOnly? CheckOut,
    string? Remarks
);
