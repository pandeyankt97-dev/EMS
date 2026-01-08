using EMS.Core.DTOs;
using EMS.Core.Entities;
using EMS.Infrastructure.Auth;
using EMS.Infrastructure.Data;
using EMS.Infrastructure.Services;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;

namespace EMS.Api.Controllers;

[ApiController]
[Route("api/[controller]")]
public class AuthController : ControllerBase
{
    private readonly UserManager<ApplicationUser> _userManager;
    private readonly SignInManager<ApplicationUser> _signInManager;
    private readonly JwtTokenService _jwt;
    private readonly AppDbContext _db;
    private readonly EmployeeCodeGenerator _codeGen;

    public AuthController(
        UserManager<ApplicationUser> userManager,
        SignInManager<ApplicationUser> signInManager,
        JwtTokenService jwt,
        AppDbContext db,
        EmployeeCodeGenerator codeGen)
    {
        _userManager = userManager;
        _signInManager = signInManager;
        _jwt = jwt;
        _db = db;
        _codeGen = codeGen;
    }

    [HttpPost("register")]
    public async Task<ActionResult<AuthResponse>> Register(RegisterRequest req, CancellationToken ct)
    {
        var existing = await _userManager.FindByEmailAsync(req.Email);
        if (existing != null) return BadRequest("Email already exists.");

        // Create employee record
        var empCode = await _codeGen.GenerateAsync(ct);
        var employee = new Employee
        {
            EmployeeCode = empCode,
            FullName = req.FullName,
            Email = req.Email,
            DateOfJoining = DateOnly.FromDateTime(DateTime.Today),
            IsActive = true
        };
        _db.Employees.Add(employee);
        await _db.SaveChangesAsync(ct);

        var user = new ApplicationUser
        {
            UserName = req.Email,
            Email = req.Email,
            EmailConfirmed = true,
            EmployeeId = employee.Id
        };

        var created = await _userManager.CreateAsync(user, req.Password);
        if (!created.Succeeded)
        {
            // rollback employee
            _db.Employees.Remove(employee);
            await _db.SaveChangesAsync(ct);
            return BadRequest(created.Errors.Select(e => e.Description));
        }

        await _userManager.AddToRoleAsync(user, "Employee");

        var token = await _jwt.CreateTokenAsync(user);
        return Ok(new AuthResponse(token, user.Email!, "Employee", employee.Id));
    }

    [HttpPost("login")]
    [AllowAnonymous]
    public async Task<IActionResult> Login(LoginRequest request)
    {
        ApplicationUser? user = null;

        // Try email first
        if (!string.IsNullOrWhiteSpace(request.Email))
        {
            user = await _userManager.FindByEmailAsync(request.Email);
        }

        // Fallback to username
        if (user == null && !string.IsNullOrWhiteSpace(request.UserName))
        {
            user = await _userManager.FindByNameAsync(request.UserName);
        }

        if (user == null)
            return Unauthorized("Invalid credentials");

        var valid = await _userManager.CheckPasswordAsync(user, request.Password);
        if (!valid)
            return Unauthorized("Invalid credentials");

        var roles = await _userManager.GetRolesAsync(user);


        // ✅ CORRECT TOKEN CREATION
        var token = await _jwt.CreateTokenAsync(user);

        return Ok(new
        {
            token,
            roles,
            user.Email,
            user.UserName,
            user.EmployeeId
        });
    }


}
