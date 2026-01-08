using System.Security.Claims;
using EMS.Core.DTOs;
using EMS.Core.Entities;
using EMS.Infrastructure.Data;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;

namespace EMS.Api.Controllers;

[ApiController]
[Route("api/[controller]")]
[Authorize]
public class PayrollController : ControllerBase
{
    private readonly AppDbContext _db;
    public PayrollController(AppDbContext db) => _db = db;

    [HttpPost("generate")]
    [Authorize(Roles = "Admin,HR")]
    public async Task<IActionResult> Generate(PayrollGenerateRequest req, CancellationToken ct)
    {
        if (req.Month < 1 || req.Month > 12) return BadRequest("Invalid month.");

        var emps = await _db.Employees.AsNoTracking().Where(e => e.IsActive).ToListAsync(ct);

        foreach (var e in emps)
        {
            var exists = await _db.Payslips.AnyAsync(p => p.EmployeeId == e.Id && p.Year == req.Year && p.Month == req.Month, ct);
            if (exists) continue;

            var basic = e.BasicSalary;
            var hra = Math.Round(basic * 0.40m, 2);
            var allowances = Math.Round(basic * 0.20m, 2);
            var deductions = Math.Round(basic * 0.12m, 2);
            var net = basic + hra + allowances - deductions;

            _db.Payslips.Add(new Payslip
            {
                EmployeeId = e.Id,
                Year = req.Year,
                Month = req.Month,
                Basic = basic,
                Hra = hra,
                Allowances = allowances,
                Deductions = deductions,
                NetPay = net
            });
        }

        await _db.SaveChangesAsync(ct);
        return NoContent();
    }

    [HttpGet("my")]
    [Authorize(Roles = "Employee,Admin,HR")]
    public async Task<ActionResult<IEnumerable<PayslipDto>>> My(
    [FromQuery] int year,
    [FromQuery] int month,
    [FromQuery] int? employeeId,
    CancellationToken ct)
    {
        int empId;

        if (User.IsInRole("Admin") || User.IsInRole("HR"))
        {
            if (!employeeId.HasValue) return BadRequest("employeeId is required for Admin/HR.");
            empId = employeeId.Value;
        }
        else
        {
            var empIdText = User.FindFirstValue("employeeId");
            if (!int.TryParse(empIdText, out empId)) return BadRequest("EmployeeId missing in token.");
        }

        var items = await _db.Payslips
            .Include(p => p.Employee)
            .AsNoTracking()
            .Where(p => p.EmployeeId == empId && p.Year == year && p.Month == month)
            .OrderByDescending(p => p.Id)
            .Select(p => new PayslipDto(
                p.Id, p.EmployeeId, p.Employee!.FullName, p.Year, p.Month,
                p.Basic, p.Hra, p.Allowances, p.Deductions, p.NetPay, p.GeneratedAtUtc))
            .ToListAsync(ct);

        return Ok(items);
    }

    [HttpGet("search")]
    [Authorize(Roles = "Admin,HR")]
    public async Task<ActionResult<PagedResult<PayslipDto>>> Search([FromQuery] int year, [FromQuery] int month, [FromQuery] int page = 1, [FromQuery] int pageSize = 20, CancellationToken ct = default)
    {
        page = Math.Max(1, page);
        pageSize = Math.Clamp(pageSize, 10, 200);

        var q = _db.Payslips.Include(p => p.Employee).AsNoTracking()
            .Where(p => p.Year == year && p.Month == month);

        var total = await q.CountAsync(ct);
        var items = await q
            .OrderByDescending(p => p.Id)
            .Skip((page - 1) * pageSize)
            .Take(pageSize)
            .Select(p => new PayslipDto(p.Id, p.EmployeeId, p.Employee!.FullName, p.Year, p.Month, p.Basic, p.Hra, p.Allowances, p.Deductions, p.NetPay, p.GeneratedAtUtc))
            .ToListAsync(ct);

        return Ok(new PagedResult<PayslipDto>(items, total, page, pageSize));
    }
}
