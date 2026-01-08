namespace EMS.Core.Entities;

public class Payslip
{
    public int Id { get; set; }
    public int EmployeeId { get; set; }
    public Employee? Employee { get; set; }

    public int Year { get; set; }
    public int Month { get; set; } // 1-12

    public decimal Basic { get; set; }
    public decimal Hra { get; set; }
    public decimal Allowances { get; set; }
    public decimal Deductions { get; set; }
    public decimal NetPay { get; set; }

    public DateTime GeneratedAtUtc { get; set; } = DateTime.UtcNow;
}
