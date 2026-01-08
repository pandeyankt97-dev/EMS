using System.Security.Claims;
using EMS.Core;
using EMS.Core.DTOs;
using EMS.Infrastructure.Data;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;

namespace EMS.Api.Controllers;

[ApiController]
[Route("api/[controller]")]
[Authorize] // any authenticated user can hit this controller, specific actions still restricted
public class ReportsController : ControllerBase
{
    private readonly AppDbContext _db;
    public ReportsController(AppDbContext db) => _db = db;

    // -------------------------
    // ? Admin/HR (Org-wide)
    // -------------------------

    [HttpGet("dashboard-kpi")]
    [Authorize(Roles = "Admin,HR")]
    public async Task<ActionResult<DashboardKpiDto>> DashboardKpi(CancellationToken ct)
    {
        var total = await _db.Employees.CountAsync(ct);
        var active = await _db.Employees.CountAsync(e => e.IsActive, ct);
        var pendingLeaves = await _db.LeaveRequests.CountAsync(l => l.Status == RequestStatus.Pending, ct);
        var pendingRes = await _db.ResignationRequests.CountAsync(r => r.Status == RequestStatus.Pending, ct);
        var openTickets = await _db.FeedbackTickets.CountAsync(t => t.Status == RequestStatus.Pending, ct);

        return Ok(new DashboardKpiDto(total, active, pendingLeaves, pendingRes, openTickets));
    }

    [HttpGet("dept-headcount")]
    [Authorize(Roles = "Admin,HR")]
    public async Task<ActionResult<IEnumerable<DeptHeadcountDto>>> DeptHeadcount(CancellationToken ct)
    {
        var grouped = await _db.Employees
            .AsNoTracking()
            .GroupBy(e => e.DepartmentId)
            .Select(g => new { DepartmentId = g.Key, Count = g.Count() })
            .ToListAsync(ct);

        var deptMap = await _db.Departments
            .AsNoTracking()
            .Select(d => new { d.Id, d.Name })
            .ToDictionaryAsync(x => x.Id, x => x.Name, ct);

        var result = grouped
            .Select(x =>
            {
                var name = (x.DepartmentId != null && deptMap.TryGetValue(x.DepartmentId.Value, out var n))
                    ? n
                    : "Unassigned";

                return new DeptHeadcountDto(name, x.Count);
            })
            .OrderByDescending(x => x.Count)
            .ToList();

        return Ok(result);
    }

    [HttpGet("attendance-summary")]
    [Authorize(Roles = "Admin,HR")]
    public async Task<ActionResult<AttendanceSummaryDto>> AttendanceSummary(
        [FromQuery] int year,
        [FromQuery] int month,
        CancellationToken ct)
    {
        month = Math.Clamp(month, 1, 12);

        var items = await _db.Attendances.AsNoTracking()
            .Where(a => a.Date.Year == year && a.Date.Month == month)
            .ToListAsync(ct);

        var present = items.Count(a => a.Status == AttendanceStatus.Present);
        var absent = items.Count(a => a.Status == AttendanceStatus.Absent);
        var leave = items.Count(a => a.Status == AttendanceStatus.Leave);

        return Ok(new AttendanceSummaryDto(year, month, present, absent, leave));
    }

    [HttpGet("payroll-summary")]
    [Authorize(Roles = "Admin,HR")]
    public async Task<ActionResult<PayrollSummaryDto>> PayrollSummary(
        [FromQuery] int year,
        [FromQuery] int month,
        CancellationToken ct)
    {
        month = Math.Clamp(month, 1, 12);

        var total = await _db.Payslips.AsNoTracking()
            .Where(p => p.Year == year && p.Month == month)
            .SumAsync(p => (decimal?)p.NetPay, ct) ?? 0m;

        return Ok(new PayrollSummaryDto(year, month, total));
    }

    // -------------------------
    // ? Employee-safe Org KPI (Total/Active only)
    // -------------------------

    [HttpGet("dashboard-kpi-lite")]
    [Authorize(Roles = "Admin,HR,Employee")]
    public async Task<ActionResult<DashboardKpiLiteDto>> DashboardKpiLite(CancellationToken ct)
    {
        var total = await _db.Employees.CountAsync(ct);
        var active = await _db.Employees.CountAsync(e => e.IsActive, ct);
        return Ok(new DashboardKpiLiteDto(total, active));
    }

    // -------------------------
    // ? Any user (Self)
    // -------------------------

    [HttpGet("my-profile-summary")]
    public async Task<ActionResult<MyProfileSummaryDto>> MyProfileSummary(CancellationToken ct)
    {
        var employeeId = await ResolveEmployeeIdAsync(ct);

        var dto = await _db.Employees.AsNoTracking()
            .Where(e => e.Id == employeeId)
            .Select(e => new MyProfileSummaryDto(
                e.Id,
                e.EmployeeCode,
                e.FullName,
                e.Email,
                e.Phone,
                e.Address,
                e.DateOfBirth,
                e.DateOfJoining,
                e.BasicSalary
            ))
            .FirstOrDefaultAsync(ct);

        return dto == null ? NotFound() : Ok(dto);
    }

    [HttpGet("my-attendance-summary")]
    public async Task<ActionResult<AttendanceSummaryDto>> MyAttendanceSummary(
        [FromQuery] int year,
        [FromQuery] int month,
        CancellationToken ct)
    {
        month = Math.Clamp(month, 1, 12);
        var employeeId = await ResolveEmployeeIdAsync(ct);

        var items = await _db.Attendances.AsNoTracking()
            .Where(a => a.EmployeeId == employeeId && a.Date.Year == year && a.Date.Month == month)
            .ToListAsync(ct);

        var present = items.Count(a => a.Status == AttendanceStatus.Present);
        var absent = items.Count(a => a.Status == AttendanceStatus.Absent);
        var leave = items.Count(a => a.Status == AttendanceStatus.Leave);

        return Ok(new AttendanceSummaryDto(year, month, present, absent, leave));
    }

    [HttpGet("my-payroll-summary")]
    public async Task<ActionResult<PayrollSummaryDto>> MyPayrollSummary(
        [FromQuery] int year,
        [FromQuery] int month,
        CancellationToken ct)
    {
        month = Math.Clamp(month, 1, 12);
        var employeeId = await ResolveEmployeeIdAsync(ct);

        var total = await _db.Payslips.AsNoTracking()
            .Where(p => p.EmployeeId == employeeId && p.Year == year && p.Month == month)
            .SumAsync(p => (decimal?)p.NetPay, ct) ?? 0m;

        return Ok(new PayrollSummaryDto(year, month, total));
    }

    // -------------------------
    // ? Helper: resolve logged-in EmployeeId
    // -------------------------
    private async Task<int> ResolveEmployeeIdAsync(CancellationToken ct)
    {
        // 1) Best: employeeId stored in JWT claim
        var empIdText = User.FindFirstValue("employeeId");
        if (int.TryParse(empIdText, out var empId) && empId > 0)
            return empId;

        // 2) Fallback: email -> Employees.Email (case-insensitive)
        var email = User.FindFirstValue(ClaimTypes.Email) ?? User.FindFirstValue("email");
        if (!string.IsNullOrWhiteSpace(email))
        {
            var normEmail = email.Trim().ToLower();

            var empFromEmail = await _db.Employees.AsNoTracking()
                .Where(e => e.Email != null && e.Email.ToLower() == normEmail)
                .Select(e => e.Id)
                .FirstOrDefaultAsync(ct);

            if (empFromEmail > 0) return empFromEmail;
        }

        // 3) Last fallback: NameIdentifier might be EmployeeId as string (only if you set it that way)
        var nameId = User.FindFirstValue(ClaimTypes.NameIdentifier) ?? User.FindFirstValue("sub");
        if (int.TryParse(nameId, out var empId2) && empId2 > 0)
            return empId2;

        throw new UnauthorizedAccessException("Unable to resolve employee for logged-in user.");
    }
}
