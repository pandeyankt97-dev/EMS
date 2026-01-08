namespace EMS.Core.DTOs
{
    public record LeaveMonthResponseDto(
     LeaveMonthSummaryDto Summary,
     List<LeaveDto> Items
 );
}
