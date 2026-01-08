namespace EMS.Core.Entities;

public class Employee
{
    public int Id { get; set; }

    public required string EmployeeCode { get; set; } // e.g. EMP0001
    public required string FullName { get; set; }
    public string? Email { get; set; }
    public string? Phone { get; set; }

    public DateOnly? DateOfBirth { get; set; }
    public DateOnly? DateOfJoining { get; set; }

    public int? DepartmentId { get; set; }
    public Department? Department { get; set; }

    public int? PositionId { get; set; }
    public Position? Position { get; set; }

    public decimal BasicSalary { get; set; } = 25000;

    public string? Address { get; set; }
    public bool IsActive { get; set; } = true;

    public DateTime CreatedAtUtc { get; set; } = DateTime.UtcNow;
    public DateTime? UpdatedAtUtc { get; set; }
}
