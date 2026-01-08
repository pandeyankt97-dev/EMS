namespace EMS.Core.DTOs;

public record EmployeeCreateDto(
    string FullName,
    string? Email,
    string? Phone,
    int? DepartmentId,
    int? PositionId,
    DateOnly? DateOfBirth,
    DateOnly? DateOfJoining,
    decimal BasicSalary,
    string? Address,
    bool IsActive,
    bool CreateLogin,
    string? TempPassword
);

public record EmployeeUpdateDto(
    string FullName,
    string? Phone,
    int? DepartmentId,
    int? PositionId,
    DateOnly? DateOfBirth,
    DateOnly? DateOfJoining,
    decimal BasicSalary,
    string? Address,
    bool IsActive
);

public record EmployeeDto(
    int Id,
    string EmployeeCode,
    string FullName,
    string? Email,
    string? Phone,
    string? Department,
    string? Position,
    decimal BasicSalary,
    bool IsActive
);
