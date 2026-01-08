namespace EMS.Core;

public enum AttendanceStatus
{
    Present = 1,
    Absent = 2,
    Leave = 3,
    Holiday = 4
}

public enum LeaveType
{
    Casual = 1,
    Sick = 2,
    Earned = 3,
    Unpaid = 4
}

public enum RequestStatus
{
    Pending = 1,
    Approved = 2,
    Rejected = 3,
    Cancelled = 4
}
