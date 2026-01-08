namespace EMS.Infrastructure.Data;

using System.Security.Claims;
using System.Text.Json;
using EMS.Core.Entities;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Diagnostics;
using Microsoft.AspNetCore.Http;


public class AuditSaveChangesInterceptor : SaveChangesInterceptor
{
    private readonly IHttpContextAccessor _httpContextAccessor;

    public AuditSaveChangesInterceptor(IHttpContextAccessor httpContextAccessor)
    {
        _httpContextAccessor = httpContextAccessor;
    }

    public override ValueTask<InterceptionResult<int>> SavingChangesAsync(
        DbContextEventData eventData,
        InterceptionResult<int> result,
        CancellationToken cancellationToken = default)
    {
        if (eventData.Context is AppDbContext db)
        {
            var http = _httpContextAccessor.HttpContext;
            var userId = http?.User?.FindFirstValue(ClaimTypes.NameIdentifier);
            var userEmail = http?.User?.FindFirstValue(ClaimTypes.Email);

            var entries = db.ChangeTracker.Entries()
                .Where(e => e.State == EntityState.Added || e.State == EntityState.Modified || e.State == EntityState.Deleted)
                .Where(e => e.Entity is not AuditLog) // don't self-log
                .ToList();

            foreach (var e in entries)
            {
                var entityName = e.Metadata.ClrType.Name;
                var action = e.State.ToString().ToUpperInvariant();

                string? entityId = null;
                var pk = e.Properties.FirstOrDefault(p => p.Metadata.IsPrimaryKey());
                if (pk != null) entityId = pk.CurrentValue?.ToString();

                var details = new Dictionary<string, object?>()
                {
                    ["State"] = e.State.ToString(),
                    ["Entity"] = entityName
                };

                if (e.State == EntityState.Modified)
                {
                    var modified = e.Properties.Where(p => p.IsModified).ToDictionary(p => p.Metadata.Name, p => p.CurrentValue);
                    details["Modified"] = modified;
                }
                else if (e.State == EntityState.Added)
                {
                    var values = e.Properties.ToDictionary(p => p.Metadata.Name, p => p.CurrentValue);
                    details["Added"] = values;
                }
                else if (e.State == EntityState.Deleted)
                {
                    var values = e.Properties.ToDictionary(p => p.Metadata.Name, p => p.OriginalValue);
                    details["Deleted"] = values;
                }

                db.AuditLogs.Add(new AuditLog
                {
                    Action = action,
                    Entity = entityName,
                    EntityId = entityId,
                    UserId = userId,
                    UserEmail = userEmail,
                    TimestampUtc = DateTime.UtcNow,
                    DetailsJson = JsonSerializer.Serialize(details)
                });
            }
        }

        return base.SavingChangesAsync(eventData, result, cancellationToken);
    }
}
