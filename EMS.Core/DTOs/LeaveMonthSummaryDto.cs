namespace EMS.Core.DTOs
{
    public record LeaveMonthSummaryDto(
    int Total,
    int Pending,
    int Approved,
    int Rejected,
    int Cancelled
);

}
