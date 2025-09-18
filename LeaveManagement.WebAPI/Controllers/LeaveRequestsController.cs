using FluentValidation;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Mvc;
using System.Security.Claims;
using static LeaveMgmt.Application.DTOs.DTOs;
using static LeaveMgmt.Application.Interfaces.Abstractions;

namespace LeaveManagement.WebAPI.Controllers
{
    [Route("api/[controller]")]
    [ApiController]
    [Authorize] // Employee or Admin
    public class LeaveRequestsController : ControllerBase
    {
        private readonly ILeaveService _svc;
        private readonly IValidator<CreateLeaveRequestDto> _validator;


        public LeaveRequestsController(ILeaveService svc, IValidator<CreateLeaveRequestDto> validator)
        { _svc = svc; _validator = validator; }

        private string UserEmail =>
            User.FindFirstValue(ClaimTypes.Email)
            ?? User.Identity?.Name
            ?? throw new UnauthorizedAccessException("Email claim not found.");

        /// POST: /api/leave-requests
        [HttpPost]
        [ProducesResponseType(typeof(LeaveRequestDto), StatusCodes.Status200OK)]
        [ProducesResponseType(StatusCodes.Status400BadRequest)]
        [ProducesResponseType(StatusCodes.Status409Conflict)]
        public async Task<IActionResult> Create([FromBody] CreateLeaveRequestDto dto, CancellationToken ct)
        {
            var v = await _validator.ValidateAsync(dto, ct);

            if (!v.IsValid)
            {
                foreach (var e in v.Errors)
                {
                    ModelState.AddModelError(e.PropertyName, e.ErrorMessage);
                }
                return ValidationProblem(ModelState);  // 400 with ValidationProblemDetails
            }

            try
            {
                var res = await _svc.CreateAsync(UserEmail, dto, ct);
                return Ok(res);
            }
            catch (InvalidOperationException ex) // overlap
            {
                return Conflict(new ProblemDetails { Title = ex.Message });
            }
        }

        /// GET: /api/leave-requests/mine
        [HttpGet("mine")]
        [ProducesResponseType(typeof(IEnumerable<LeaveRequestDto>), StatusCodes.Status200OK)]
        public async Task<IActionResult> Mine(CancellationToken ct)
            => Ok(await _svc.GetMineAsync(UserEmail, ct));




        /// GET: /api/Balances/me
        /// Returns the employee’s leave balance (entitled, approvedDaysYTD, remaining)
        [HttpGet("me")]
        [ProducesResponseType(typeof(BalanceMeDto), StatusCodes.Status200OK)]
        [ProducesResponseType(StatusCodes.Status401Unauthorized)]
        [ProducesResponseType(StatusCodes.Status403Forbidden)]
        public async Task<ActionResult<BalanceMeDto>> Me(CancellationToken ct)
        {
            // Get email from JWT claims (works with ClaimTypes.Email or "email")
            var email = User.FindFirstValue(ClaimTypes.Email)
                        ?? User.FindFirst("email")?.Value;

            if (string.IsNullOrWhiteSpace(email))
                return Unauthorized(); // no email in token

            var dto = await _svc.GetMyBalanceAsync(email, ct);
            return Ok(dto);
        }
    }
}
