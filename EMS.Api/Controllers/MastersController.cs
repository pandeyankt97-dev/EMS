using EMS.Infrastructure.Data;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;

namespace EMS.Api.Controllers;

[ApiController]
[Route("api/[controller]")]
[Authorize(Roles = "Admin,HR")]
public class MastersController : ControllerBase
{
    private readonly AppDbContext _db;
    public MastersController(AppDbContext db) => _db = db;

    // ---------------------------
    // Departments
    // ---------------------------

    [HttpGet("departments")]
    public async Task<IActionResult> Departments(CancellationToken ct)
    {
        var items = await _db.Departments.AsNoTracking()
            .OrderBy(x => x.Name)
            .Select(x => new { id = x.Id, name = x.Name, isActive = x.IsActive })
            .ToListAsync(ct);

        return Ok(items);
    }

    public record DepartmentCreateDto(string Name, string? Description, bool IsActive);
    public record DepartmentUpdateDto(string Name, string? Description, bool IsActive);

    [HttpPost("departments")]
    public async Task<IActionResult> CreateDepartment([FromBody] DepartmentCreateDto dto, CancellationToken ct)
    {
        if (string.IsNullOrWhiteSpace(dto.Name))
            return BadRequest("Department name is required.");

        var exists = await _db.Departments.AnyAsync(x => x.Name == dto.Name.Trim(), ct);
        if (exists) return BadRequest("Department already exists.");

        var entity = new EMS.Core.Entities.Department
        {
            Name = dto.Name.Trim(),
            Description = dto.Description ?? "",
            IsActive = dto.IsActive
        };

        _db.Departments.Add(entity);
        await _db.SaveChangesAsync(ct);

        return Ok(new { id = entity.Id, name = entity.Name, isActive = entity.IsActive });
    }

    [HttpPut("departments/{id:int}")]
    public async Task<IActionResult> UpdateDepartment(int id, [FromBody] DepartmentUpdateDto dto, CancellationToken ct)
    {
        if (string.IsNullOrWhiteSpace(dto.Name))
            return BadRequest("Department name is required.");

        var entity = await _db.Departments.FirstOrDefaultAsync(x => x.Id == id, ct);
        if (entity == null) return NotFound();

        var newName = dto.Name.Trim();
        var exists = await _db.Departments.AnyAsync(x => x.Id != id && x.Name == newName, ct);
        if (exists) return BadRequest("Department name already exists.");

        entity.Name = newName;
        entity.Description = dto.Description ?? "";
        entity.IsActive = dto.IsActive;

        await _db.SaveChangesAsync(ct);
        return NoContent();
    }

    [HttpDelete("departments/{id:int}")]
    public async Task<IActionResult> DeleteDepartment(int id, CancellationToken ct)
    {
        var entity = await _db.Departments.FirstOrDefaultAsync(x => x.Id == id, ct);
        if (entity == null) return NotFound();

        _db.Departments.Remove(entity);
        await _db.SaveChangesAsync(ct);
        return NoContent();
    }

    // ---------------------------
    // Positions
    // ---------------------------

    [HttpGet("positions")]
    public async Task<IActionResult> Positions(CancellationToken ct)
    {
        var items = await _db.Positions.AsNoTracking()
            .OrderBy(x => x.Title)
            .Select(x => new { id = x.Id, title = x.Title, isActive = x.IsActive })
            .ToListAsync(ct);

        return Ok(items);
    }

    public record PositionCreateDto(string Title, string? Description, bool IsActive);
    public record PositionUpdateDto(string Title, string? Description, bool IsActive);

    [HttpPost("positions")]
    public async Task<IActionResult> CreatePosition([FromBody] PositionCreateDto dto, CancellationToken ct)
    {
        if (string.IsNullOrWhiteSpace(dto.Title))
            return BadRequest("Position title is required.");

        var exists = await _db.Positions.AnyAsync(x => x.Title == dto.Title.Trim(), ct);
        if (exists) return BadRequest("Position already exists.");

        var entity = new EMS.Core.Entities.Position
        {
            Title = dto.Title.Trim(),
            Description = dto.Description ?? "",
            IsActive = dto.IsActive
        };

        _db.Positions.Add(entity);
        await _db.SaveChangesAsync(ct);

        return Ok(new { id = entity.Id, title = entity.Title, isActive = entity.IsActive });
    }

    [HttpPut("positions/{id:int}")]
    public async Task<IActionResult> UpdatePosition(int id, [FromBody] PositionUpdateDto dto, CancellationToken ct)
    {
        if (string.IsNullOrWhiteSpace(dto.Title))
            return BadRequest("Position title is required.");

        var entity = await _db.Positions.FirstOrDefaultAsync(x => x.Id == id, ct);
        if (entity == null) return NotFound();

        var newTitle = dto.Title.Trim();
        var exists = await _db.Positions.AnyAsync(x => x.Id != id && x.Title == newTitle, ct);
        if (exists) return BadRequest("Position title already exists.");

        entity.Title = newTitle;
        entity.Description = dto.Description ?? "";
        entity.IsActive = dto.IsActive;

        await _db.SaveChangesAsync(ct);
        return NoContent();
    }

    [HttpDelete("positions/{id:int}")]
    public async Task<IActionResult> DeletePosition(int id, CancellationToken ct)
    {
        var entity = await _db.Positions.FirstOrDefaultAsync(x => x.Id == id, ct);
        if (entity == null) return NotFound();

        _db.Positions.Remove(entity);
        await _db.SaveChangesAsync(ct);
        return NoContent();
    }
}
