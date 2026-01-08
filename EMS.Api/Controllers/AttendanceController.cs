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
public class AttendanceController : ControllerBase
{
    private readonly AppDbContext _db;
    public AttendanceController(AppDbContext db) => _db = db;

    [HttpGet("month")]
    [Authorize(Roles = "Admin,HR")]
    public async Task<ActionResult<PagedResult<AttendanceMonthRowDto>>> Month([FromQuery] int year, [FromQuery] int month, [FromQuery] int page = 1, [FromQuery] int pageSize = 25, [FromQuery] string? q = null, CancellationToken ct = default)
    {
        page = Math.Max(1, page);
        pageSize = Math.Clamp(pageSize, 10, 200);
        q = (q ?? "").Trim();

        var query = _db.Attendances
            .Include(a => a.Employee)
            .AsNoTracking()
            .Where(a => a.Date.Year == year && a.Date.Month == month);

        if (!string.IsNullOrWhiteSpace(q))
        {
            query = query.Where(a =>
                a.Employee!.FullName.Contains(q) ||
                a.Employee.EmployeeCode.Contains(q) ||
                (a.Employee.Email != null && a.Employee.Email.Contains(q)));
        }

        var total = await query.CountAsync(ct);

        var items = await query
            .OrderByDescending(a => a.Date)
            .ThenBy(a => a.Employee!.FullName)
            .Skip((page - 1) * pageSize)
            .Take(pageSize)
            .Select(a => new AttendanceMonthRowDto(
                a.Id,
                a.EmployeeId,
                a.Employee!.EmployeeCode,
                a.Employee.FullName,
                a.Date,
                a.Status,
                a.CheckIn,
                a.CheckOut,
                a.Remarks
            ))
            .ToListAsync(ct);

        return Ok(new PagedResult<AttendanceMonthRowDto>(items, total, page, pageSize));
    }

    // ----------------------------------------------------
    // MARK ATTENDANCE (Employee + Admin/HR)
    // ----------------------------------------------------
    [HttpPost("mark")]
    [Authorize(Roles = "Employee,Admin,HR")]
    public async Task<IActionResult> Mark(AttendanceMarkDto dto, CancellationToken ct)
    {
        if (dto.Date == default)
            return BadRequest("Date is required.");

        if (dto.Status < 1 || dto.Status > 4)
            return BadRequest("Invalid Status. Allowed values: 1..4.");

        int empId;
        var isAdminOrHr = User.IsInRole("Admin") || User.IsInRole("HR");

        if (isAdminOrHr)
        {
            if (dto.EmployeeId == null || dto.EmployeeId <= 0)
                return BadRequest("EmployeeId is required for Admin/HR.");

            empId = dto.EmployeeId.Value;
        }
        else
        {
            var empIdText = User.FindFirstValue("employeeId");
            if (!int.TryParse(empIdText, out empId) || empId <= 0)
                return Unauthorized("EmployeeId missing in token.");
        }

        var status = (AttendanceStatus)dto.Status;

        TimeOnly? checkIn = null;
        TimeOnly? checkOut = null;

        if (status == AttendanceStatus.Present)
        {
            if (!string.IsNullOrWhiteSpace(dto.CheckIn))
            {
                if (!TimeOnly.TryParse(dto.CheckIn, out var t1))
                    return BadRequest("Invalid CheckIn time. Use HH:mm:ss.");
                checkIn = t1;
            }

            if (!string.IsNullOrWhiteSpace(dto.CheckOut))
            {
                if (!TimeOnly.TryParse(dto.CheckOut, out var t2))
                    return BadRequest("Invalid CheckOut time. Use HH:mm:ss.");
                checkOut = t2;
            }

            if (checkIn == null)
                return BadRequest("CheckIn is required when Status is Present.");
        }

        // ----------------------------
        // 3?? Check approved leave
        // ----------------------------
        var hasApprovedLeave = await _db.LeaveRequests.AsNoTracking()
            .AnyAsync(l =>
                l.EmployeeId == empId &&
                l.Status == RequestStatus.Approved &&
                l.FromDate <= dto.Date &&
                l.ToDate >= dto.Date,
                ct);

        // ? Present / Absent blocked if leave exists
        if (hasApprovedLeave && status != AttendanceStatus.Leave)
        {
            return Conflict("Leave already approved on this date. You cannot mark Present or Absent.");
        }

        // ? Leave marking blocked if NO approved leave exists
        if (!hasApprovedLeave && status == AttendanceStatus.Leave)
        {
            return Conflict("You cannot mark Leave unless an approved leave exists for this date.");
        }

        // ----------------------------
        // 4?? Fetch existing attendance
        // ----------------------------
        var attendance = await _db.Attendances
            .FirstOrDefaultAsync(a => a.EmployeeId == empId && a.Date == dto.Date, ct);

        // ? Prevent overwriting Present/Absent with Leave
        if (attendance != null &&
            (attendance.Status == AttendanceStatus.Present || attendance.Status == AttendanceStatus.Absent) &&
            status == AttendanceStatus.Leave)
        {
            return Conflict("Attendance already marked Present/Absent. Apply leave instead.");
        }

        if (attendance == null)
        {
            attendance = new Attendance
            {
                EmployeeId = empId,
                Date = dto.Date
            };
            _db.Attendances.Add(attendance);
        }

        // ----------------------------
        // 5?? Apply values
        // ----------------------------
        attendance.Status = status;
        attendance.CheckIn = status == AttendanceStatus.Present ? checkIn : null;
        attendance.CheckOut = status == AttendanceStatus.Present ? checkOut : null;
        attendance.Remarks = dto.Remarks;

        await _db.SaveChangesAsync(ct);
        return NoContent();
    }

    [HttpGet("my")]
    [Authorize(Roles = "Admin,HR,Employee")]
    public async Task<ActionResult<IEnumerable<AttendanceDto>>> My([FromQuery] int year, [FromQuery] int month, [FromQuery] int? employeeId, CancellationToken ct)
    {
        int empId;

        // Employee -> use token claim
        if (User.IsInRole("Employee"))
        {
            var empIdText = User.FindFirstValue("employeeId");
            if (!int.TryParse(empIdText, out empId) || empId <= 0)
                return BadRequest("EmployeeId missing in token.");
        }
        else
        {
            // Admin/HR -> must pass employeeId
            if (employeeId == null || employeeId <= 0)
                return BadRequest("employeeId is required for Admin/HR.");

            empId = employeeId.Value;
        }

        var items = await _db.Attendances
            .Include(a => a.Employee)
            .AsNoTracking()
            .Where(a => a.EmployeeId == empId && a.Date.Year == year && a.Date.Month == month)
            .OrderByDescending(a => a.Date)
            .Select(a => new AttendanceDto(
                a.Id, a.EmployeeId, a.Employee!.FullName, a.Date, a.Status, a.CheckIn, a.CheckOut, a.Remarks))
            .ToListAsync(ct);

        return Ok(items);
    }


    [HttpGet("search")]
    [Authorize(Roles = "Admin,HR")]
    public async Task<ActionResult<PagedResult<AttendanceDto>>> Search([FromQuery] int? employeeId, [FromQuery] int year, [FromQuery] int month, [FromQuery] int page = 1, [FromQuery] int pageSize = 20, CancellationToken ct = default)
    {
        page = Math.Max(1, page);
        pageSize = Math.Clamp(pageSize, 10, 200);

        var q = _db.Attendances.Include(a => a.Employee).AsNoTracking()
            .Where(a => a.Date.Year == year && a.Date.Month == month);

        if (employeeId.HasValue) q = q.Where(a => a.EmployeeId == employeeId.Value);

        var total = await q.CountAsync(ct);
        var items = await q
            .OrderByDescending(a => a.Date)
            .Skip((page - 1) * pageSize)
            .Take(pageSize)
            .Select(a => new AttendanceDto(a.Id, a.EmployeeId, a.Employee!.FullName, a.Date, a.Status, a.CheckIn, a.CheckOut, a.Remarks))
            .ToListAsync(ct);

        return Ok(new PagedResult<AttendanceDto>(items, total, page, pageSize));
    }
}
