using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;
using static LeaveMgmt.Application.DTOs.DTOs;

namespace LeaveMgmt.Application.Interfaces
{
    public class Abstractions
    {


        public interface IAuthService
        {
            // Optional CancellationToken with default keeps call sites simple
            Task<(string token, string email, string role)> LoginAsync(
                string email,
                string password,
                CancellationToken ct = default);
        }

        public interface ILeaveService
        {
            Task<LeaveRequestDto> CreateAsync(string employeeEmail, CreateLeaveRequestDto dto, CancellationToken ct);
            Task<IEnumerable<LeaveRequestDto>> GetMineAsync(string employeeEmail, CancellationToken ct);
            Task<IEnumerable<LeaveRequestDto>> GetPendingNext30Async(CancellationToken ct);
            Task ApproveAsync(Guid id, CancellationToken ct);
            Task RejectAsync(Guid id, CancellationToken ct);
            Task<BalanceMeDto> GetMyBalanceAsync(string employeeEmail, CancellationToken ct);
        }
    }
}
