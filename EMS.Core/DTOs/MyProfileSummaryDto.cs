namespace EMS.Core.DTOs
{
    public record MyProfileSummaryDto(
         int EmployeeId,
         string EmployeeCode,
         string FullName,
         string? Email,

         string? Phone,       // ✅ NEW
         string? Address,     // ✅ NEW

         DateOnly? DateOfBirth,
         DateOnly? DateOfJoining,
         decimal BasicSalary
     );
}
