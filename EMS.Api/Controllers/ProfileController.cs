using System.Security.Claims;
using EMS.Core.DTOs;
using EMS.Infrastructure.Auth;
using EMS.Infrastructure.Data;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;

namespace EMS.Api.Controllers;

[ApiController]
[Route("api/[controller]")]
[Authorize]
public class ProfileController : ControllerBase
{
    private readonly AppDbContext _db;
    public ProfileController(AppDbContext db) => _db = db;

    [HttpGet("me")]
    public async Task<IActionResult> Me(CancellationToken ct)
    {
        var empIdText = User.FindFirstValue("employeeId");
        if (!int.TryParse(empIdText, out var empId)) return Ok(new { });

        var emp = await _db.Employees
            .Include(e => e.Department)
            .Include(e => e.Position)
            .AsNoTracking()
            .FirstOrDefaultAsync(e => e.Id == empId, ct);

        return emp == null ? NotFound() : Ok(emp);
    }

    [HttpPut("me")]
    public async Task<IActionResult> UpdateMe(EmployeeUpdateDto dto, CancellationToken ct)
    {
        var empIdText = User.FindFirstValue("employeeId");
        if (!int.TryParse(empIdText, out var empId)) return BadRequest("EmployeeId not found in token.");

        var emp = await _db.Employees.FirstOrDefaultAsync(e => e.Id == empId, ct);
        if (emp == null) return NotFound();

        // Employees can update limited fields (no salary, no active)
        emp.FullName = dto.FullName;
        emp.Phone = dto.Phone;
        emp.DepartmentId = dto.DepartmentId;
        emp.PositionId = dto.PositionId;
        emp.DateOfBirth = dto.DateOfBirth;
        emp.Address = dto.Address;
        emp.UpdatedAtUtc = DateTime.UtcNow;

        await _db.SaveChangesAsync(ct);
        return NoContent();
    }
}
