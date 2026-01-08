namespace EMS.Core.DTOs
{
    public class EmployeeCreateRequest
    {
        public string FullName { get; set; } = "";
        public string Email { get; set; } = "";
        public string Phone { get; set; } = "";
        public int DepartmentId { get; set; }
        public int PositionId { get; set; }
        public DateTime DateOfBirth { get; set; }
        public DateTime DateOfJoining { get; set; }
        public decimal BasicSalary { get; set; }
        public string Address { get; set; } = "";
        public bool IsActive { get; set; } = true;

        public bool CreateLogin { get; set; } = true;            // NEW
        public string? TempPassword { get; set; }                 // NEW (optional)
    }

}
