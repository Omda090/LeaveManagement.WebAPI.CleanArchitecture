using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace LeaveMgmt.Domain.Entities
{
    public enum LeaveStatus { Pending = 0, Approved = 1, Rejected = 2 }
    public enum LeaveType { Annual = 0, Sick = 1, Unpaid = 2 }
    public class LeaveRequest
    {
        public Guid Id { get; set; } = Guid.NewGuid();

        public string EmployeeId { get; set; } = default!;
        public AppUser Employee { get; set; } = default!;

        public LeaveType Type { get; set; } = LeaveType.Annual;

        public DateOnly StartDate { get; set; }
        public DateOnly EndDate { get; set; }
        public string Reason { get; set; } = string.Empty;

        public LeaveStatus Status { get; set; } = LeaveStatus.Pending;
        public DateTime CreatedUtc { get; set; } = DateTime.UtcNow;

    }
}
