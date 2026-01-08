using System.Security.Claims;
using EMS.Core;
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
public class LeavesController : ControllerBase
{
    private readonly AppDbContext _db;
    public LeavesController(AppDbContext db) => _db = db;

    // =========================
    // APPLY
    // =========================
    [HttpPost("apply")]
    [Authorize(Roles = "Employee,Admin,HR")]
    public async Task<IActionResult> Apply(LeaveApplyDto dto, CancellationToken ct)
    {
        // ? validation: required dates
        if (dto.FromDate == default || dto.ToDate == default)
            return BadRequest("FromDate and ToDate are required.");

        if (dto.ToDate < dto.FromDate)
            return BadRequest("ToDate cannot be before FromDate.");

        int empId;
        var isAdminOrHr = User.IsInRole("Admin") || User.IsInRole("HR");

        if (isAdminOrHr)
        {
            if (dto.EmployeeId == null)
                return BadRequest("EmployeeId is required for Admin/HR.");

            empId = dto.EmployeeId.Value;
        }
        else
        {
            var empIdText = User.FindFirstValue("employeeId");
            if (!int.TryParse(empIdText, out empId))
                return BadRequest("EmployeeId missing in token.");
        }

        // ? prevent overlap for Pending/Approved
        var hasOverlapLeave = await _db.LeaveRequests.AsNoTracking()
            .AnyAsync(l =>
                l.EmployeeId == empId &&
                (l.Status == RequestStatus.Pending || l.Status == RequestStatus.Approved) &&
                l.FromDate <= dto.ToDate &&
                l.ToDate >= dto.FromDate,
                ct);

        if (hasOverlapLeave)
            return Conflict("Leave already exists (Pending/Approved) for the selected date range.");

        // ? block leave apply if Present/Absent already marked
        var hasAttendanceConflict = await _db.Attendances.AsNoTracking()
            .AnyAsync(a =>
                a.EmployeeId == empId &&
                a.Date >= dto.FromDate &&
                a.Date <= dto.ToDate &&
                (a.Status == AttendanceStatus.Present || a.Status == AttendanceStatus.Absent),
                ct);

        if (hasAttendanceConflict)
            return Conflict("Attendance already marked Present/Absent for one or more selected dates. Leave cannot be applied.");

        // ? Admin/HR correction entries become Approved immediately
        var initialStatus = isAdminOrHr ? RequestStatus.Approved : RequestStatus.Pending;

        var leave = new LeaveRequest
        {
            EmployeeId = empId,
            LeaveType = dto.LeaveType,
            FromDate = dto.FromDate,
            ToDate = dto.ToDate,
            Reason = dto.Reason,
            Status = initialStatus
        };

        _db.LeaveRequests.Add(leave);
        await _db.SaveChangesAsync(ct);

        // ? If approved (Admin/HR correction), sync Attendances table immediately
        if (initialStatus == RequestStatus.Approved)
        {
            await UpsertLeaveAttendanceRangeAsync(empId, dto.FromDate, dto.ToDate, leave.Id, ct);
        }

        return NoContent();
    }

    // ? helper: creates/updates attendance rows for each date in leave range
    private async Task UpsertLeaveAttendanceRangeAsync(int empId, DateOnly from, DateOnly to, int leaveRequestId, CancellationToken ct)
    {
        var dates = Enumerable.Range(0, to.DayNumber - from.DayNumber + 1)
            .Select(i => from.AddDays(i))
            .ToList();

        var existing = await _db.Attendances
            .Where(a => a.EmployeeId == empId && dates.Contains(a.Date))
            .ToListAsync(ct);

        foreach (var d in dates)
        {
            var row = existing.FirstOrDefault(x => x.Date == d);
            if (row == null)
            {
                _db.Attendances.Add(new Attendance
                {
                    EmployeeId = empId,
                    Date = d,
                    Status = AttendanceStatus.Leave,
                    CheckIn = null,
                    CheckOut = null,
                    Remarks = $"Leave (Approved #{leaveRequestId})"
                });
            }
            else
            {
                row.Status = AttendanceStatus.Leave;
                row.CheckIn = null;
                row.CheckOut = null;

                var prev = string.IsNullOrWhiteSpace(row.Remarks) ? "" : (row.Remarks + " | ");
                row.Remarks = prev + $"Leave (Approved #{leaveRequestId})";
            }
        }

        await _db.SaveChangesAsync(ct);
    }

    // =========================
    // LIST VIEW
    // =========================
    [HttpGet("my")]
    [Authorize(Roles = "Employee")]
    public async Task<ActionResult<IEnumerable<LeaveDto>>> My(CancellationToken ct)
    {
        var empIdText = User.FindFirstValue("employeeId");
        if (!int.TryParse(empIdText, out var empId))
            return BadRequest("EmployeeId missing in token.");

        var items = await _db.LeaveRequests
            .Include(l => l.Employee)
            .AsNoTracking()
            .Where(l => l.EmployeeId == empId)
            .OrderByDescending(l => l.Id)
            .Select(l => new LeaveDto(
                l.Id,
                l.EmployeeId,
                l.Employee!.FullName,
                l.LeaveType,
                l.FromDate,
                l.ToDate,
                l.Status,
                l.CreatedAtUtc
            ))
            .ToListAsync(ct);

        return Ok(items);
    }

    [HttpGet("pending")]
    [Authorize(Roles = "Admin,HR")]
    public async Task<ActionResult<IEnumerable<LeaveDto>>> Pending(CancellationToken ct)
    {
        var items = await _db.LeaveRequests
            .Include(l => l.Employee)
            .AsNoTracking()
            .Where(l => l.Status == RequestStatus.Pending)
            .OrderByDescending(l => l.Id)
            .Select(l => new LeaveDto(
                l.Id,
                l.EmployeeId,
                l.Employee!.FullName,
                l.LeaveType,
                l.FromDate,
                l.ToDate,
                l.Status,
                l.CreatedAtUtc
            ))
            .ToListAsync(ct);

        return Ok(items);
    }

    // =========================
    // MONTHLY VIEW (NEW)
    // =========================

    // Employee monthly leaves
    // GET: /api/Leaves/my/month?year=2026&month=1
    [HttpGet("my/month")]
    [Authorize(Roles = "Employee")]
    public async Task<ActionResult<LeaveMonthResponseDto>> MyMonth([FromQuery] int year, [FromQuery] int month, CancellationToken ct)
    {
        if (year < 2000 || year > 2100) return BadRequest("Invalid year.");
        if (month < 1 || month > 12) return BadRequest("Invalid month.");

        var empIdText = User.FindFirstValue("employeeId");
        if (!int.TryParse(empIdText, out var empId))
            return BadRequest("EmployeeId missing in token.");

        var monthStart = new DateOnly(year, month, 1);
        var monthEnd = monthStart.AddMonths(1).AddDays(-1);

        var items = await _db.LeaveRequests
            .Include(l => l.Employee)
            .AsNoTracking()
            .Where(l => l.EmployeeId == empId)
            // ? overlap condition with month window
            .Where(l => l.FromDate <= monthEnd && l.ToDate >= monthStart)
            .OrderByDescending(l => l.Id)
            .Select(l => new LeaveDto(
                l.Id,
                l.EmployeeId,
                l.Employee!.FullName,
                l.LeaveType,
                l.FromDate,
                l.ToDate,
                l.Status,
                l.CreatedAtUtc
            ))
            .ToListAsync(ct);

        var summary = BuildSummary(items);
        return Ok(new LeaveMonthResponseDto(summary, items));
    }

    // Admin/HR monthly leaves for all users
    // GET: /api/Leaves/month?year=2026&month=1&q=ANKIT
    [HttpGet("month")]
    [Authorize(Roles = "Admin,HR")]
    public async Task<ActionResult<LeaveMonthResponseDto>> Month([FromQuery] int year, [FromQuery] int month, [FromQuery] string? q, CancellationToken ct)
    {
        if (year < 2000 || year > 2100) return BadRequest("Invalid year.");
        if (month < 1 || month > 12) return BadRequest("Invalid month.");

        q = (q ?? "").Trim();

        var monthStart = new DateOnly(year, month, 1);
        var monthEnd = monthStart.AddMonths(1).AddDays(-1);

        var query = _db.LeaveRequests
            .Include(l => l.Employee)
            .AsNoTracking()
            // ? overlap condition with month window
            .Where(l => l.FromDate <= monthEnd && l.ToDate >= monthStart);

        if (!string.IsNullOrWhiteSpace(q))
        {
            var qu = q.ToUpper();
            query = query.Where(l =>
                (l.Employee!.FullName ?? "").ToUpper().Contains(qu)
            // If you later add EmployeeCode to your entity, add it here too
            // || (l.Employee.EmployeeCode ?? "").ToUpper().Contains(qu)
            );
        }

        var items = await query
            .OrderByDescending(l => l.Id)
            .Select(l => new LeaveDto(
                l.Id,
                l.EmployeeId,
                l.Employee!.FullName,
                l.LeaveType,
                l.FromDate,
                l.ToDate,
                l.Status,
                l.CreatedAtUtc
            ))
            .ToListAsync(ct);

        var summary = BuildSummary(items);
        return Ok(new LeaveMonthResponseDto(summary, items));
    }

    private static LeaveMonthSummaryDto BuildSummary(List<LeaveDto> items)
    {
        return new LeaveMonthSummaryDto(
            Total: items.Count,
            Pending: items.Count(x => x.Status == RequestStatus.Pending),
            Approved: items.Count(x => x.Status == RequestStatus.Approved),
            Rejected: items.Count(x => x.Status == RequestStatus.Rejected),
            Cancelled: items.Count(x => x.Status == RequestStatus.Cancelled)
        );
    }

    // =========================
    // DECIDE
    // =========================
    [HttpPut("{id:int}/decide")]
    [Authorize(Roles = "Admin,HR")]
    public async Task<IActionResult> Decide(int id, LeaveDecisionDto dto, CancellationToken ct)
    {
        if (dto.Status is not (RequestStatus.Approved or RequestStatus.Rejected))
            return BadRequest("Status must be Approved or Rejected.");

        var item = await _db.LeaveRequests.FirstOrDefaultAsync(l => l.Id == id, ct);
        if (item == null) return NotFound();
        if (item.Status != RequestStatus.Pending) return BadRequest("Already processed.");

        item.Status = dto.Status;
        item.DecisionRemarks = dto.Remarks;
        item.DecisionByUserId = User.FindFirstValue(ClaimTypes.NameIdentifier);
        item.DecisionAtUtc = DateTime.UtcNow;

        await _db.SaveChangesAsync(ct);

        // ? Sync attendance on approval
        if (dto.Status == RequestStatus.Approved)
        {
            await UpsertLeaveAttendanceRangeAsync(item.EmployeeId, item.FromDate, item.ToDate, item.Id, ct);
        }

        return NoContent();
    }
}
