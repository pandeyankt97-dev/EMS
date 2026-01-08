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
public class PositionsController : ControllerBase
{
    private readonly AppDbContext _db;
    public PositionsController(AppDbContext db) => _db = db;

    [HttpGet]
    public async Task<IEnumerable<Position>> GetAll(CancellationToken ct) =>
        await _db.Positions.OrderByDescending(x => x.Id).ToListAsync(ct);

    [HttpGet("dropdown")]
    [AllowAnonymous]
    public async Task<IEnumerable<IdNameDto>> Dropdown(CancellationToken ct) =>
        await _db.Positions.Where(p => p.IsActive)
            .OrderBy(p => p.Title)
            .Select(p => new IdNameDto(p.Id, p.Title))
            .ToListAsync(ct);

    [HttpPost]
    public async Task<ActionResult<Position>> Create(Position req, CancellationToken ct)
    {
        _db.Positions.Add(req);
        await _db.SaveChangesAsync(ct);
        return Ok(req);
    }

    [HttpPut("{id:int}")]
    public async Task<IActionResult> Update(int id, Position req, CancellationToken ct)
    {
        var item = await _db.Positions.FindAsync([id], ct);
        if (item == null) return NotFound();

        item.Title = req.Title;
        item.Description = req.Description;
        item.IsActive = req.IsActive;

        await _db.SaveChangesAsync(ct);
        return NoContent();
    }

    [HttpDelete("{id:int}")]
    public async Task<IActionResult> Delete(int id, CancellationToken ct)
    {
        var item = await _db.Positions.FindAsync([id], ct);
        if (item == null) return NotFound();

        _db.Positions.Remove(item);
        await _db.SaveChangesAsync(ct);
        return NoContent();
    }
}
