namespace EMS.Core.Entities;

using EMS.Core;

public class ResignationRequest
{
    public int Id { get; set; }
    public int EmployeeId { get; set; }
    public Employee? Employee { get; set; }

    public DateOnly ProposedLastWorkingDay { get; set; }
    public string? Reason { get; set; }

    public RequestStatus Status { get; set; } = RequestStatus.Pending;
    public string? DecisionByUserId { get; set; }
    public DateTime? DecisionAtUtc { get; set; }
    public string? DecisionRemarks { get; set; }

    public DateTime CreatedAtUtc { get; set; } = DateTime.UtcNow;
}
