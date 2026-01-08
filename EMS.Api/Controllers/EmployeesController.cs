using EMS.Core.DTOs;
using EMS.Core.Entities;
using EMS.Infrastructure.Auth;
using EMS.Infrastructure.Data;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;

namespace EMS.Api.Controllers;

[ApiController]
[Route("api/[controller]")]
[Authorize(Roles = "Admin,HR")]
public class EmployeesController : ControllerBase
{
    private readonly AppDbContext _db;
    private readonly UserManager<ApplicationUser> _userManager;

    public EmployeesController(AppDbContext db, UserManager<ApplicationUser> userManager)
    {
        _db = db;
        _userManager = userManager;
    }

    [HttpGet]
    public async Task<ActionResult<PagedResult<EmployeeDto>>> Search([FromQuery] string? q, [FromQuery] int page = 1, [FromQuery] int pageSize = 10, CancellationToken ct = default)
    {
        page = Math.Max(1, page);
        pageSize = Math.Clamp(pageSize, 5, 100);
        q = (q ?? string.Empty).Trim();

        var query = _db.Employees
            .Include(e => e.Department)
            .Include(e => e.Position)
            .AsNoTracking()
            .AsQueryable();

        if (!string.IsNullOrWhiteSpace(q))
        {
            query = query.Where(e =>
                e.FullName.Contains(q) ||
                (e.Email != null && e.Email.Contains(q)) ||
                e.EmployeeCode.Contains(q));
        }

        var total = await query.CountAsync(ct);

        var items = await query
            .OrderByDescending(e => e.Id)
            .Skip((page - 1) * pageSize)
            .Take(pageSize)
            .Select(e => new EmployeeDto(
                e.Id,
                e.EmployeeCode,
                e.FullName,
                e.Email,
                e.Phone,
                e.Department != null ? e.Department.Name : null,
                e.Position != null ? e.Position.Title : null,
                e.BasicSalary,
                e.IsActive
            ))
            .ToListAsync(ct);

        return Ok(new PagedResult<EmployeeDto>(items, total, page, pageSize));
    }

    [HttpGet("{id:int}")]
    public async Task<ActionResult<Employee>> Get(int id, CancellationToken ct)
    {
        var emp = await _db.Employees.AsNoTracking().FirstOrDefaultAsync(x => x.Id == id, ct);
        return emp == null ? NotFound() : Ok(emp);
    }

    [HttpPost]
    public async Task<ActionResult> Create(EmployeeCreateDto dto, CancellationToken ct)
    {
        if (string.IsNullOrWhiteSpace(dto.FullName))
            return BadRequest("FullName is required.");

        if (dto.CreateLogin && string.IsNullOrWhiteSpace(dto.Email))
            return BadRequest("Email is required when CreateLogin = true.");

        if (!string.IsNullOrWhiteSpace(dto.Email))
        {
            var exists = await _db.Employees.AnyAsync(e => e.Email == dto.Email, ct);
            if (exists)
                return BadRequest("Employee with this email already exists.");
        }

        var code = await new EMS.Infrastructure.Services.EmployeeCodeGenerator(_db).GenerateAsync(ct);

        var emp = new Employee
        {
            EmployeeCode = code,
            FullName = dto.FullName,
            Email = dto.Email,
            Phone = dto.Phone,
            DepartmentId = dto.DepartmentId,
            PositionId = dto.PositionId,
            DateOfBirth = dto.DateOfBirth,
            DateOfJoining = dto.DateOfJoining,
            BasicSalary = dto.BasicSalary,
            Address = dto.Address,
            IsActive = dto.IsActive
        };

        _db.Employees.Add(emp);
        await _db.SaveChangesAsync(ct);

        string? generatedPassword = null;

        if (dto.CreateLogin)
        {
            var existingUser = await _userManager.FindByEmailAsync(dto.Email!);
            if (existingUser != null)
                return BadRequest("Login user already exists with this email.");

            generatedPassword = string.IsNullOrWhiteSpace(dto.TempPassword)
                ? EMS.Infrastructure.Services.PasswordGenerator.Generate(10)
                : dto.TempPassword;

            var user = new ApplicationUser
            {
                UserName = dto.Email,
                Email = dto.Email,
                EmailConfirmed = true,
                PhoneNumber = dto.Phone,
                EmployeeId = emp.Id
            };

            var result = await _userManager.CreateAsync(user, generatedPassword);
            if (!result.Succeeded)
            {
                _db.Employees.Remove(emp);
                await _db.SaveChangesAsync(ct);
                return BadRequest(result.Errors);
            }

            await _userManager.AddToRoleAsync(user, "Employee");
        }

        return Ok(new
        {
            emp.Id,
            emp.EmployeeCode,
            emp.FullName,
            emp.Email,
            emp.IsActive,
            loginCreated = dto.CreateLogin,
            tempPassword = generatedPassword
        });
    }

    [HttpPut("{id:int}")]
    public async Task<IActionResult> Update(int id, EmployeeUpdateDto dto, CancellationToken ct)
    {
        var emp = await _db.Employees.FirstOrDefaultAsync(x => x.Id == id, ct);
        if (emp == null) return NotFound();

        emp.FullName = dto.FullName;
        emp.Phone = dto.Phone;
        emp.DepartmentId = dto.DepartmentId;
        emp.PositionId = dto.PositionId;
        emp.DateOfBirth = dto.DateOfBirth;
        emp.DateOfJoining = dto.DateOfJoining;
        emp.BasicSalary = dto.BasicSalary;
        emp.Address = dto.Address;
        emp.IsActive = dto.IsActive;
        emp.UpdatedAtUtc = DateTime.UtcNow;

        await _db.SaveChangesAsync(ct);
        return NoContent();
    }

    [HttpDelete("{id:int}")]
    public async Task<IActionResult> Delete(int id, CancellationToken ct)
    {
        var emp = await _db.Employees.FirstOrDefaultAsync(x => x.Id == id, ct);
        if (emp == null) return NotFound();
        _db.Employees.Remove(emp);
        await _db.SaveChangesAsync(ct);
        return NoContent();
    }
}
