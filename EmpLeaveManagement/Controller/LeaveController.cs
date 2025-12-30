using EmpLeaveManagement.Data;
using EmpLeaveManagement.Models;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;

namespace LeaveManagementApi.Controllers
{
    [Route("api/[controller]")]
    [ApiController]
    public class LeaveController : ControllerBase
    {
        private readonly AppDbContext _context;

        public LeaveController(AppDbContext context)
        {
            _context = context;
        }

        // Apply Leave
        [HttpPost("apply")]
        public async Task<IActionResult> ApplyLeave([FromBody] ApplyLeaveDto request)
        {
            if (request.FromDate > request.ToDate)
            {
                return BadRequest("FromDate cannot be after ToDate.");
            }

            var employee = await _context.Employees.FindAsync(request.EmployeeId);
            if (employee == null || !employee.IsActive)
            {
                return BadRequest("Employee does not exist or is inactive.");
            }

            var leaveRequest = new LeaveRequest
            {
                EmployeeId = request.EmployeeId,
                FromDate = request.FromDate,
                ToDate = request.ToDate,
                Reason = request.Reason,
                Status = LeaveStatus.Pending
            };

            _context.LeaveRequests.Add(leaveRequest);
            await _context.SaveChangesAsync();

            return Ok(new { Message = "Leave applied successfully", LeaveId = leaveRequest.Id });
        }

        // View Leaves (With Filters)
        [HttpGet("view")]
        public async Task<IActionResult> ViewLeaves(
            string userRole,
            int? employeeFilterId,
            LeaveStatus? statusFilter,
            DateTime? fromDate,
            DateTime? toDate)
        {
            var query = _context.LeaveRequests.Include(l => l.Employee).AsQueryable();

            if (userRole.Equals("Manager", StringComparison.OrdinalIgnoreCase))
            {
                query = query.Where(l => l.Status == LeaveStatus.Pending);
            }
            else if (!userRole.Equals("HR", StringComparison.OrdinalIgnoreCase))
            {
                return Unauthorized("Invalid Role.");
            }

            if (employeeFilterId.HasValue)
            {
                query = query.Where(l => l.EmployeeId == employeeFilterId);
            }

            if (statusFilter.HasValue)
            {
                query = query.Where(l => l.Status == statusFilter);
            }

            if (fromDate.HasValue && toDate.HasValue)
            {
                query = query.Where(l => l.FromDate >= fromDate && l.ToDate <= toDate);
            }

            var result = await query.Select(l => new
            {
                l.Id,
                EmployeeName = l.Employee.Name,
                l.FromDate,
                l.ToDate,
                Status = l.Status.ToString(),
                l.Reason
            }).ToListAsync();

            return Ok(result);
        }

        // Approve or Reject
        [HttpPut("approve-reject")]
        public async Task<IActionResult> ApproveRejectLeave([FromBody] ApproveRejectDto dto)
        {
            var manager = await _context.Employees.FindAsync(dto.ManagerId);
            if (manager == null || manager.Role != "Manager")
            {
                return Unauthorized("Only Managers can perform this action.");
            }

                var leave = await _context.LeaveRequests.FindAsync(dto.LeaveRequestId);
            if (leave == null)
            {
                return NotFound("Leave request not found.");
            }

            if (leave.Status != LeaveStatus.Pending)
            {
                return BadRequest($"Leave is already {leave.Status}. Cannot modify.");
            }

            leave.Status = dto.IsApproved ? LeaveStatus.Approved : LeaveStatus.Rejected;
            await _context.SaveChangesAsync();

            return Ok(new { Message = $"Leave request {leave.Status}" });
        }

        // Cancel Leave
        [HttpPut("cancel/{id}")]
        public async Task<IActionResult> CancelLeave(int id)
        {
            var leave = await _context.LeaveRequests.FindAsync(id);
            if (leave == null) return NotFound("Leave request not found.");

            if (leave.Status != LeaveStatus.Pending)
                return BadRequest("Only Pending leave requests can be cancelled.");

            leave.Status = LeaveStatus.Cancelled;
            await _context.SaveChangesAsync();

            return Ok(new { Message = "Leave request cancelled successfully." });
        }

        // Reporting
        [HttpGet("reporting/stats")]
        public async Task<IActionResult> GetLeaveStats()
        {
            var employeeStats = await _context.LeaveRequests
                .Where(l => l.Status == LeaveStatus.Approved)
                .GroupBy(l => new { l.EmployeeId, l.Employee.Name })
                .Select(g => new
                {
                    Employee = g.Key.Name,
                    TotalApprovedLeaves = g.Count(),
                    TotalDays = g.Sum(l => EF.Functions.DateDiffDay(l.FromDate, l.ToDate) + 1)
                })
                .ToListAsync();

            var statusStats = await _context.LeaveRequests
                .GroupBy(l => l.Status)
                .Select(g => new
                {
                    Status = g.Key.ToString(),
                    Count = g.Count()
                })
                .ToListAsync();

            return Ok(new { EmployeeWiseStats = employeeStats, OverallStatusStats = statusStats });
        }
    }
}