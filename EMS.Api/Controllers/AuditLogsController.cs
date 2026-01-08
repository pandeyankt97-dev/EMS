using EMS.Core.Entities;
using EMS.Infrastructure.Data;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;

namespace EMS.Api.Controllers;

[ApiController]
[Route("api/[controller]")]
[Authorize(Roles = "Admin")]
public class AuditLogsController : ControllerBase
{
    private readonly AppDbContext _db;
    public AuditLogsController(AppDbContext db) => _db = db;

    [HttpGet]
    public async Task<IEnumerable<AuditLog>> Get([FromQuery] int take = 200, CancellationToken ct = default)
    {
        take = Math.Clamp(take, 50, 1000);
        return await _db.AuditLogs.AsNoTracking().OrderByDescending(a => a.Id).Take(take).ToListAsync(ct);
    }
}
