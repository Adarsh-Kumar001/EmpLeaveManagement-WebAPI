using System.ComponentModel.DataAnnotations.Schema;

namespace EmpLeaveManagement.Models
{
    public class LeaveRequest
    {
        public int Id { get; set; }
        public int EmployeeId { get; set; }
        public DateTime FromDate { get; set; }
        public DateTime ToDate { get; set; }
        public string Reason { get; set; } = string.Empty;
        public LeaveStatus Status { get; set; }

        // Navigation Property
        [ForeignKey("EmployeeId")]
        public Employee? Employee { get; set; }
    }
}
