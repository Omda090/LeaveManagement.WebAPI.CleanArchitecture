using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Mvc;
using static LeaveMgmt.Application.DTOs.DTOs;
using static LeaveMgmt.Application.Interfaces.Abstractions;

namespace LeaveManagement.WebAPI.Controllers
{
    [Route("api/[controller]")]
    [ApiController]
    [Authorize(Roles = "Admin")]
    public class AdminLeaveRequestsController : ControllerBase
    {
        private readonly ILeaveService _svc;
        public AdminLeaveRequestsController(ILeaveService svc) => _svc = svc;

        /// GET: /api/admin/leave-requests/pending-next-30
        [HttpGet("pending-next-30")]
        [ProducesResponseType(typeof(IEnumerable<LeaveRequestDto>), StatusCodes.Status200OK)]
        public async Task<IActionResult> Pending(CancellationToken ct)
            => Ok(await _svc.GetPendingNext30Async(ct));

        /// PATCH: /api/admin/leave-requests/{id}/approve
        [HttpPatch("{id:guid}/approve")]
        [ProducesResponseType(StatusCodes.Status204NoContent)]
        public async Task<IActionResult> Approve(Guid id, CancellationToken ct)
        {
            await _svc.ApproveAsync(id, ct);
            return NoContent();
        }

        /// PATCH: /api/admin/leave-requests/{id}/reject
        [HttpPatch("{id:guid}/reject")]
        [ProducesResponseType(StatusCodes.Status204NoContent)]
        public async Task<IActionResult> Reject(Guid id, CancellationToken ct)
        {
            await _svc.RejectAsync(id, ct);
            return NoContent();
        }
    }
}
