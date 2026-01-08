using EMS.Core.DTOs;
using EMS.Core.Entities;
using EMS.Infrastructure.Data;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;

namespace EMS.Api.Controllers;

[ApiController]
[Route("api/[controller]")]
[Authorize(Roles = "Admin,HR")]
public class DepartmentsController : ControllerBase
{
    private readonly AppDbContext _db;
    public DepartmentsController(AppDbContext db) => _db = db;

    [HttpGet]
    public async Task<IEnumerable<Department>> GetAll(CancellationToken ct) =>
        await _db.Departments.OrderByDescending(x => x.Id).ToListAsync(ct);

    [HttpGet("dropdown")]
    [AllowAnonymous]
    public async Task<IEnumerable<IdNameDto>> Dropdown(CancellationToken ct) =>
        await _db.Departments.Where(d => d.IsActive)
            .OrderBy(d => d.Name)
            .Select(d => new IdNameDto(d.Id, d.Name))
            .ToListAsync(ct);

    [HttpPost]
    public async Task<ActionResult<Department>> Create(Department req, CancellationToken ct)
    {
        _db.Departments.Add(req);
        await _db.SaveChangesAsync(ct);
        return Ok(req);
    }

    [HttpPut("{id:int}")]
    public async Task<IActionResult> Update(int id, Department req, CancellationToken ct)
    {
        var item = await _db.Departments.FindAsync([id], ct);
        if (item == null) return NotFound();

        item.Name = req.Name;
        item.Description = req.Description;
        item.IsActive = req.IsActive;

        await _db.SaveChangesAsync(ct);
        return NoContent();
    }

    [HttpDelete("{id:int}")]
    public async Task<IActionResult> Delete(int id, CancellationToken ct)
    {
        var item = await _db.Departments.FindAsync([id], ct);
        if (item == null) return NotFound();

        _db.Departments.Remove(item);
        await _db.SaveChangesAsync(ct);
        return NoContent();
    }
}
