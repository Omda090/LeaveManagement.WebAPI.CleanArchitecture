using LeaveMgmt.Domain.Entities;
using LeaveMgmt.Infrastructure.Data;
using LeaveMgmt.Infrastructure.Helpers;
using Microsoft.AspNetCore.Identity;
using Microsoft.EntityFrameworkCore;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;
using static LeaveMgmt.Application.DTOs.DTOs;
using static LeaveMgmt.Application.Interfaces.Abstractions;

namespace LeaveMgmt.Infrastructure.Services
{
    public class LeaveService : ILeaveService
    {
        private readonly AppDbContext _db;
        private readonly UserManager<AppUser> _userMgr;

        public LeaveService(AppDbContext db, UserManager<AppUser> userMgr)
        {
            _db = db; _userMgr = userMgr;
        }

        public async Task<LeaveRequestDto> CreateAsync(string employeeEmail, CreateLeaveRequestDto dto, CancellationToken ct)
        {
            var user = await _userMgr.FindByEmailAsync(employeeEmail)
                       ?? throw new Exception("User not found");

            // Prevent overlapping (check Pending or Approved)
            var overlaps = await _db.LeaveRequests
                .Where(x => x.EmployeeId == user.Id && x.Status != LeaveStatus.Rejected)
                .AnyAsync(x => dto.StartDate <= x.EndDate && dto.EndDate >= x.StartDate, ct);

            if (overlaps)
                throw new InvalidOperationException("Overlapping request exists.");

            var entity = new LeaveRequest
            {
                EmployeeId = user.Id,
                Type = dto.Type,
                StartDate = dto.StartDate,
                EndDate = dto.EndDate,
                Reason = dto.Reason,
                Status = LeaveStatus.Pending, // default on create (optional)
                CreatedUtc = DateTime.UtcNow
            };

            _db.LeaveRequests.Add(entity);
            await _db.SaveChangesAsync(ct);

            // ✅ Now compute BusinessDays in memory (C#), not in SQL
            //  var businessDays = AppDbContext.BusinessDays(entity.StartDate, entity.EndDate);
            var businessDays = DateHelpers.BusinessDays(entity.StartDate, entity.EndDate);


            return new LeaveRequestDto(
                entity.Id,
                user.Email!,
                entity.Type,
                entity.Reason,
                entity.StartDate,
                entity.EndDate,
                entity.Status,
                businessDays
            );
        }

        public async Task<IEnumerable<LeaveRequestDto>> GetMineAsync(string email, CancellationToken ct)
        {
            var u = await _userMgr.FindByEmailAsync(email) ?? throw new Exception("User not found");

            return await _db.LeaveRequests.AsNoTracking()
                .Where(x => x.EmployeeId == u.Id)
                .OrderByDescending(x => x.CreatedUtc)
                .Select(x => new LeaveRequestDto(
                    x.Id, u.Email!, x.Type, x.Reason, x.StartDate, x.EndDate, x.Status,
                    DateHelpers.BusinessDays(x.StartDate, x.EndDate)))
                .ToListAsync(ct);
        }

        // ⚡ Extra challenge – next 30 days pending, server-side business days
        public async Task<IEnumerable<LeaveRequestDto>> GetPendingNext30Async(CancellationToken ct)
        {
            var today = DateOnly.FromDateTime(DateTime.UtcNow.Date);
            var until = today.AddDays(30);

            return await _db.LeaveRequests.AsNoTracking()
                .Where(x => x.Status == LeaveStatus.Pending && x.StartDate <= until && x.EndDate >= today)
                .OrderBy(x => x.StartDate)
                .Select(x => new LeaveRequestDto(
                    x.Id,
                    x.Employee.Email!,
                    x.Type,
                    x.Reason,
                    x.StartDate,
                    x.EndDate,
                    x.Status,
                    DateHelpers.BusinessDays(x.StartDate, x.EndDate)))
                .ToListAsync(ct);
        }

        public async Task ApproveAsync(Guid id, CancellationToken ct)
        {
            var e = await _db.LeaveRequests.FindAsync(new object?[] { id }, ct) ?? throw new KeyNotFoundException();
            e.Status = LeaveStatus.Approved;
            await _db.SaveChangesAsync(ct);
        }

        public async Task RejectAsync(Guid id, CancellationToken ct)
        {
            var e = await _db.LeaveRequests.FindAsync(new object?[] { id }, ct) ?? throw new KeyNotFoundException();
            e.Status = LeaveStatus.Rejected;
            await _db.SaveChangesAsync(ct);
        }


        public async Task<BalanceMeDto> GetMyBalanceAsync(string email, CancellationToken ct)
        {
            var u = await _userMgr.FindByEmailAsync(email)
                     ?? throw new Exception("User not found");

            var today = DateOnly.FromDateTime(DateTime.UtcNow);
            var startOfYear = new DateOnly(today.Year, 1, 1);
            var endOfYear = new DateOnly(today.Year, 12, 31);

            // 1) Fetch only what we need from SQL
            var ranges = await _db.LeaveRequests.AsNoTracking()
                .Where(x => x.EmployeeId == u.Id
                         && x.Status == LeaveStatus.Approved
                         && x.StartDate >= startOfYear
                         && x.StartDate <= endOfYear)
                .Select(x => new { x.StartDate, x.EndDate })
                .ToListAsync(ct);         // <-- SQL ends here

            // 2) Do BusinessDays math in C#
            var approvedDays = ranges.Sum(r => DateHelpers.BusinessDays(r.StartDate, r.EndDate));

            const int Entitled = 21;
            return new BalanceMeDto(Entitled, approvedDays, Entitled - approvedDays);
        }

    }
}
