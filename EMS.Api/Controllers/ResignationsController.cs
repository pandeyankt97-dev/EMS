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
public class ResignationsController : ControllerBase
{
    private readonly AppDbContext _db;
    public ResignationsController(AppDbContext db) => _db = db;

    // -----------------------------
    // ? Helper: resolve EmployeeId
    // -----------------------------
    private async Task<int?> ResolveEmployeeIdAsync(CancellationToken ct)
    {
        // 1) Primary (preferred): employeeId claim
        var empIdText = User.FindFirstValue("employeeId");
        if (int.TryParse(empIdText, out var empId) && empId > 0)
            return empId;

        // 2) Fallback: map by user id (sub / nameidentifier)
        var userId =
            User.FindFirstValue(ClaimTypes.NameIdentifier) ??
            User.FindFirstValue("sub");

        if (!string.IsNullOrWhiteSpace(userId))
        {
            // ? If your Employees table has UserId column
            var idByUser = await _db.Employees.AsNoTracking()
                .Where(e => e.EmployeeCode == userId)
                .Select(e => (int?)e.Id)
                .FirstOrDefaultAsync(ct);

            if (idByUser.HasValue && idByUser.Value > 0)
                return idByUser.Value;
        }

        // 3) Fallback: map by email
        var email =
            User.FindFirstValue(ClaimTypes.Email) ??
            User.FindFirstValue("email");

        if (!string.IsNullOrWhiteSpace(email))
        {
            // ? If your Employees table has Email column
            var idByEmail = await _db.Employees.AsNoTracking()
                .Where(e => e.Email == email)
                .Select(e => (int?)e.Id)
                .FirstOrDefaultAsync(ct);

            if (idByEmail.HasValue && idByEmail.Value > 0)
                return idByEmail.Value;
        }

        // no mapping found
        return null;
    }

    // -----------------------------
    // ? Create resignation (Employee)
    // -----------------------------
    [HttpPost]
    public async Task<IActionResult> Create(ResignationCreateDto dto, CancellationToken ct)
    {
        var empId = await ResolveEmployeeIdAsync(ct);
        if (empId is null)
            return BadRequest("Employee not mapped to this login (employeeId missing in token and no Employee found for user/email).");

        _db.ResignationRequests.Add(new ResignationRequest
        {
            EmployeeId = empId.Value,
            ProposedLastWorkingDay = dto.ProposedLastWorkingDay,
            Reason = dto.Reason,
            Status = RequestStatus.Pending
        });

        await _db.SaveChangesAsync(ct);
        return NoContent();
    }

    // -----------------------------
    // ? My resignations (Employee/Admin)
    // - Admin token may not map to Employee => return empty
    // -----------------------------
    [HttpGet("my")]
    public async Task<ActionResult<IEnumerable<ResignationDto>>> My(CancellationToken ct)
    {
        var empId = await ResolveEmployeeIdAsync(ct);

        // If Admin/HR user doesn't have an Employee mapping, don't fail the whole page.
        if (empId is null)
            return Ok(Array.Empty<ResignationDto>());

        var items = await _db.ResignationRequests
            .Include(r => r.Employee)
            .AsNoTracking()
            .Where(r => r.EmployeeId == empId.Value)
            .OrderByDescending(r => r.Id)
            .Select(r => new ResignationDto(
                r.Id,
                r.EmployeeId,
                r.Employee!.FullName,
                r.ProposedLastWorkingDay,
                r.Reason,
                r.Status,
                r.CreatedAtUtc
            ))
            .ToListAsync(ct);

        return Ok(items);
    }

    // -----------------------------
    // ? Pending resignations (Admin/HR)
    // -----------------------------
    [HttpGet("pending")]
    [Authorize(Roles = "Admin,HR")]
    public async Task<ActionResult<IEnumerable<ResignationDto>>> Pending(CancellationToken ct)
    {
        var items = await _db.ResignationRequests
            .Include(r => r.Employee)
            .AsNoTracking()
            .Where(r => r.Status == RequestStatus.Pending)
            .OrderByDescending(r => r.Id)
            .Select(r => new ResignationDto(
                r.Id,
                r.EmployeeId,
                r.Employee!.FullName,
                r.ProposedLastWorkingDay,
                r.Reason,
                r.Status,
                r.CreatedAtUtc
            ))
            .ToListAsync(ct);

        return Ok(items);
    }

    // -----------------------------
    // ? Decide (Admin/HR)
    // -----------------------------
    [HttpPut("{id:int}/decide")]
    [Authorize(Roles = "Admin,HR")]
    public async Task<IActionResult> Decide(int id, ResignationDecisionDto dto, CancellationToken ct)
    {
        if (dto.Status is not (RequestStatus.Approved or RequestStatus.Rejected))
            return BadRequest("Status must be Approved or Rejected.");

        var item = await _db.ResignationRequests.FirstOrDefaultAsync(r => r.Id == id, ct);
        if (item == null) return NotFound();
        if (item.Status != RequestStatus.Pending) return BadRequest("Already processed.");

        item.Status = dto.Status;
        item.DecisionRemarks = dto.Remarks;
        item.DecisionByUserId = User.FindFirstValue(ClaimTypes.NameIdentifier) ?? User.FindFirstValue("sub");
        item.DecisionAtUtc = DateTime.UtcNow;

        await _db.SaveChangesAsync(ct);
        return NoContent();
    }

    // -----------------------------
    // ?? All resignations (Admin/HR)
    // -----------------------------
    [HttpGet("all")]
    [Authorize(Roles = "Admin,HR")]
    public async Task<ActionResult<IEnumerable<ResignationDto>>> All(CancellationToken ct)
    {
        var items = await _db.ResignationRequests
            .Include(r => r.Employee)
            .AsNoTracking()
            .OrderByDescending(r => r.Id)
            .Select(r => new ResignationDto(
                r.Id,
                r.EmployeeId,
                r.Employee!.FullName,
                r.ProposedLastWorkingDay,
                r.Reason,
                r.Status,
                r.CreatedAtUtc
            ))
            .ToListAsync(ct);

        return Ok(items);
    }
}
