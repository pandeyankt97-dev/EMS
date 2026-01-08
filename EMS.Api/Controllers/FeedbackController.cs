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
public class FeedbackController : ControllerBase
{
    private readonly AppDbContext _db;
    public FeedbackController(AppDbContext db) => _db = db;

    [HttpPost]
    public async Task<IActionResult> Create(FeedbackCreateDto dto, CancellationToken ct)
    {
        var empIdText = User.FindFirstValue("employeeId");
        if (!int.TryParse(empIdText, out var empId))
            return BadRequest("EmployeeId missing in token.");

        // ? priority safety clamp (1..3)
        var pr = Math.Clamp(dto.Priority, 1, 3);

        _db.FeedbackTickets.Add(new FeedbackTicket
        {
            EmployeeId = empId,
            Subject = dto.Subject,
            Message = dto.Message,
            Priority = pr, // ? NEW
            Status = RequestStatus.Pending
        });

        await _db.SaveChangesAsync(ct);
        return NoContent();
    }

    [HttpGet("my")]
    public async Task<ActionResult<IEnumerable<FeedbackDto>>> My(CancellationToken ct)
    {
        var empIdText = User.FindFirstValue("employeeId");
        if (!int.TryParse(empIdText, out var empId))
            return BadRequest("EmployeeId missing in token.");

        var items = await _db.FeedbackTickets
            .Include(t => t.Employee)
            .AsNoTracking()
            .Where(t => t.EmployeeId == empId)
            .OrderByDescending(t => t.Id)
            .Select(t => new FeedbackDto(
                t.Id,
                t.EmployeeId,
                t.Employee!.FullName,
                t.Subject,
                t.Message,
                t.Status,
                t.Priority,          // ? NEW
                t.Response,
                t.CreatedAtUtc
            ))
            .ToListAsync(ct);

        return Ok(items);
    }

    [HttpGet("all")]
    [Authorize(Roles = "Admin,HR")]
    public async Task<ActionResult<IEnumerable<FeedbackDto>>> All(CancellationToken ct)
    {
        var items = await _db.FeedbackTickets
            .Include(t => t.Employee)
            .AsNoTracking()
            .OrderByDescending(t => t.Id)
            .Select(t => new FeedbackDto(
                t.Id,
                t.EmployeeId,
                t.Employee!.FullName,
                t.Subject,
                t.Message,
                t.Status,
                t.Priority,          // ? NEW
                t.Response,
                t.CreatedAtUtc
            ))
            .ToListAsync(ct);

        return Ok(items);
    }

    [HttpPut("{id:int}/respond")]
    [Authorize(Roles = "Admin,HR")]
    public async Task<IActionResult> Respond(int id, FeedbackRespondDto dto, CancellationToken ct)
    {
        var item = await _db.FeedbackTickets.FirstOrDefaultAsync(t => t.Id == id, ct);
        if (item == null) return NotFound();

        item.Status = dto.Status;

        // ? response optional now (status-only update works)
        if (!string.IsNullOrWhiteSpace(dto.Response))
            item.Response = dto.Response;

        item.RespondedByUserId = User.FindFirstValue(ClaimTypes.NameIdentifier);
        item.RespondedAtUtc = DateTime.UtcNow;

        await _db.SaveChangesAsync(ct);
        return NoContent();
    }

    // =========================================================
    // ? NEW: COMMENT THREAD APIs
    // =========================================================

    [HttpGet("{id:int}/comments")]
    public async Task<ActionResult<IEnumerable<FeedbackCommentDto>>> Comments(int id, CancellationToken ct)
    {
        // Allow: Employee can read ONLY their own ticket comments, Admin/HR can read all
        var isAdminOrHr = User.IsInRole("Admin") || User.IsInRole("HR");
        if (!isAdminOrHr)
        {
            var empIdText = User.FindFirstValue("employeeId");
            if (!int.TryParse(empIdText, out var empId))
                return BadRequest("EmployeeId missing in token.");

            var owns = await _db.FeedbackTickets.AsNoTracking()
                .AnyAsync(t => t.Id == id && t.EmployeeId == empId, ct);

            if (!owns) return Forbid();
        }

        var items = await _db.FeedbackComments
            .AsNoTracking()
            .Where(c => c.TicketId == id)
            .OrderBy(c => c.CreatedAtUtc)
            .Select(c => new FeedbackCommentDto(
                c.Id,
                c.TicketId,
                c.Message,
                c.CreatedAtUtc,
                c.CreatedByName,
                c.CreatedByRole
            ))
            .ToListAsync(ct);

        return Ok(items);
    }

    [HttpPost("{id:int}/comments")]
    public async Task<IActionResult> AddComment(int id, FeedbackCommentCreateDto dto, CancellationToken ct)
    {
        if (string.IsNullOrWhiteSpace(dto.Message))
            return BadRequest("Comment message is required.");

        var ticket = await _db.FeedbackTickets
            .Include(t => t.Employee)
            .FirstOrDefaultAsync(t => t.Id == id, ct);

        if (ticket == null) return NotFound();

        var isAdminOrHr = User.IsInRole("Admin") || User.IsInRole("HR");
        if (!isAdminOrHr)
        {
            var empIdText = User.FindFirstValue("employeeId");
            if (!int.TryParse(empIdText, out var empId))
                return BadRequest("EmployeeId missing in token.");

            if (ticket.EmployeeId != empId) return Forbid();
        }

        var userId = User.FindFirstValue(ClaimTypes.NameIdentifier);
        var role = isAdminOrHr ? (User.IsInRole("Admin") ? "Admin" : "HR") : "Employee";

        // name fallback: if employee -> ticket employee name, else email
        var name =
            role == "Employee" ? ticket.Employee?.FullName :
            User.FindFirstValue(ClaimTypes.Email) ?? role;

        _db.FeedbackComments.Add(new FeedbackComment
        {
            TicketId = id,
            Message = dto.Message.Trim(),
            CreatedByUserId = userId,
            CreatedByRole = role,
            CreatedByName = name
        });

        await _db.SaveChangesAsync(ct);
        return NoContent();
    }

    // =========================================================
    // ? OPTIONAL (Recommended): status endpoint used by dialog buttons
    // =========================================================
    [HttpPut("{id:int}/status")]
    [Authorize(Roles = "Admin,HR")]
    public async Task<IActionResult> SetStatus(int id, [FromBody] FeedbackRespondDto dto, CancellationToken ct)
    {
        // reuse same dto: { status }
        var item = await _db.FeedbackTickets.FirstOrDefaultAsync(t => t.Id == id, ct);
        if (item == null) return NotFound();

        item.Status = dto.Status;
        item.RespondedByUserId = User.FindFirstValue(ClaimTypes.NameIdentifier);
        item.RespondedAtUtc = DateTime.UtcNow;

        await _db.SaveChangesAsync(ct);
        return NoContent();
    }
}
