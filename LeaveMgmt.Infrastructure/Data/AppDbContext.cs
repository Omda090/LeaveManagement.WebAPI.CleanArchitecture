using LeaveMgmt.Domain.Entities;
using Microsoft.AspNetCore.Identity.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Reflection;
using System.Text;
using System.Threading.Tasks;

namespace LeaveMgmt.Infrastructure.Data
{
    public class AppDbContext : IdentityDbContext<AppUser>
    {
        public DbSet<LeaveRequest> LeaveRequests => Set<LeaveRequest>();

        public AppDbContext(DbContextOptions<AppDbContext> options) : base(options) { }

        // Maps a scalar UDF "dbo.BusinessDays" so we can use it in LINQ
        public static int BusinessDays(DateOnly start, DateOnly end) => throw new NotSupportedException();

        protected override void OnModelCreating(ModelBuilder b)
        {
            base.OnModelCreating(b);

            b.Entity<LeaveRequest>(e =>
            {
                e.HasOne(x => x.Employee)
                 .WithMany()
                 .HasForeignKey(x => x.EmployeeId)
                 .OnDelete(DeleteBehavior.Restrict);

                e.Property(x => x.Status).HasConversion<int>();
                e.Property(x => x.Type).HasConversion<int>();
            });

            b.HasDbFunction(typeof(AppDbContext).GetMethod(nameof(BusinessDays), BindingFlags.Public | BindingFlags.Static)!)
                .HasSchema("dbo")
                .HasName("BusinessDays");
        }
    }
}
