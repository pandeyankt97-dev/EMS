namespace EMS.Infrastructure.Services;

using Microsoft.EntityFrameworkCore;
using EMS.Infrastructure.Data;

public class EmployeeCodeGenerator
{
    private readonly AppDbContext _db;
    public EmployeeCodeGenerator(AppDbContext db) => _db = db;

    public async Task<string> GenerateAsync(CancellationToken ct)
    {
        // EMP0001 pattern
        var last = await _db.Employees
            .OrderByDescending(e => e.Id)
            .Select(e => e.EmployeeCode)
            .FirstOrDefaultAsync(ct);

        var next = 1;
        if (!string.IsNullOrWhiteSpace(last))
        {
            var digits = new string(last.Where(char.IsDigit).ToArray());
            if (int.TryParse(digits, out var n)) next = n + 1;
        }

        return $"EMP{next:0000}";
    }
}
