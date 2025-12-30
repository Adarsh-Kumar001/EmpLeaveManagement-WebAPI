namespace EmpLeaveManagement.Models
{
    public class ApplyLeaveDto
    {
        public int EmployeeId { get; set; }
        public DateTime FromDate { get; set; }
        public DateTime ToDate { get; set; }
        public string Reason { get; set; } = string.Empty;
    }

    public class ApproveRejectDto
    {
        public int ManagerId { get; set; }
        public int LeaveRequestId { get; set; }
        public bool IsApproved { get; set; }
    }
}