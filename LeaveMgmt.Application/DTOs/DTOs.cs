using LeaveMgmt.Domain.Entities;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace LeaveMgmt.Application.DTOs
{
    public class DTOs
    {
        public record LoginRequest(string Email, string Password);
        public record LoginResponse(string Token, string Email, string Role);

        public record CreateLeaveRequestDto(LeaveType Type, DateOnly StartDate, DateOnly EndDate, string Reason);
        public record LeaveRequestDto(Guid Id, string EmployeeEmail, LeaveType Type, string? Reason, DateOnly StartDate, DateOnly EndDate, LeaveStatus Status, int BusinessDays);

        public record BalanceMeDto(int Entitled, int ApprovedDaysYTD, int Remaining);
    }
}
