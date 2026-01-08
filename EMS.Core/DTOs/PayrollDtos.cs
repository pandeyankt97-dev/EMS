namespace EMS.Core.DTOs;

public record PayrollGenerateRequest(int Year, int Month);
public record PayslipDto(int Id, int EmployeeId, string EmployeeName, int Year, int Month, decimal Basic, decimal Hra, decimal Allowances, decimal Deductions, decimal NetPay, DateTime GeneratedAtUtc);
