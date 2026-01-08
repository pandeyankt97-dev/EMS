namespace EMS.Infrastructure.Data;

using EMS.Core.Entities;
using EMS.Infrastructure.Auth;
using Microsoft.AspNetCore.Identity.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore;

public class AppDbContext : IdentityDbContext<ApplicationUser>
{
    public AppDbContext(DbContextOptions<AppDbContext> options) : base(options) { }

    public DbSet<Department> Departments => Set<Department>();
    public DbSet<Position> Positions => Set<Position>();
    public DbSet<Employee> Employees => Set<Employee>();
    public DbSet<Attendance> Attendances => Set<Attendance>();
    public DbSet<LeaveRequest> LeaveRequests => Set<LeaveRequest>();
    public DbSet<Payslip> Payslips => Set<Payslip>();
    public DbSet<FeedbackTicket> FeedbackTickets => Set<FeedbackTicket>();
    public DbSet<ResignationRequest> ResignationRequests => Set<ResignationRequest>();
    public DbSet<AuditLog> AuditLogs => Set<AuditLog>();
    public DbSet<FeedbackComment> FeedbackComments => Set<FeedbackComment>();
    protected override void OnModelCreating(ModelBuilder builder)
    {
        base.OnModelCreating(builder);

        builder.Entity<Employee>()
            .HasIndex(x => x.EmployeeCode)
            .IsUnique();

        builder.Entity<Attendance>()
            .HasIndex(x => new { x.EmployeeId, x.Date })
            .IsUnique();

        builder.Entity<Payslip>()
            .HasIndex(x => new { x.EmployeeId, x.Year, x.Month })
            .IsUnique();

        builder.Entity<Department>().Property(x => x.Name).HasMaxLength(150);
        builder.Entity<Position>().Property(x => x.Title).HasMaxLength(150);
        builder.Entity<Employee>().Property(x => x.EmployeeCode).HasMaxLength(30);
        builder.Entity<Employee>().Property(x => x.FullName).HasMaxLength(200);

        builder.Entity<Employee>()
            .Property(x => x.BasicSalary)
            .HasColumnType("decimal(18,2)");

        builder.Entity<Payslip>()
            .Property(x => x.NetPay)
            .HasColumnType("decimal(18,2)");

        builder.Entity<FeedbackComment>()
        .HasOne(x => x.Ticket)
        .WithMany(t => t.Comments)
        .HasForeignKey(x => x.TicketId)
        .OnDelete(DeleteBehavior.Cascade);
    }
}
