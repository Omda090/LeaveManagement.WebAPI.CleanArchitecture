using LeaveMgmt.Domain.Entities;
using LeaveMgmt.Infrastructure.Data;
using Microsoft.AspNetCore.Authentication.JwtBearer;
using Microsoft.AspNetCore.Identity;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.IdentityModel.Tokens;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Security.Claims;
using System.Text;
using System.Threading.Tasks;
using static LeaveMgmt.Application.Interfaces.Abstractions;

namespace LeaveMgmt.Infrastructure.Services
{
    public static class DependencyInjection
    {
        public static IServiceCollection AddInfrastructure(this IServiceCollection services, IConfiguration cfg)
        {
            services.AddDbContext<AppDbContext>(opt =>
                opt.UseSqlServer(cfg.GetConnectionString("DefaultConnection")));

            // Identity for API
            services.AddIdentityCore<AppUser>(o =>
            {
                o.Password.RequireNonAlphanumeric = false;
                o.Password.RequireUppercase = false;
                o.Password.RequiredLength = 6;
            })
            .AddRoles<IdentityRole>()
            .AddEntityFrameworkStores<AppDbContext>();

            // ---------- JWT (single place) ----------
            var keyStr = cfg["Jwt:Key"]
                         ?? throw new InvalidOperationException("Jwt:Key missing from configuration.");
            var issuer = cfg["Jwt:ValidIssuer"];
            var audience = cfg["Jwt:ValidAudience"];

            var key = new SymmetricSecurityKey(Encoding.UTF8.GetBytes(keyStr));

            services.AddAuthentication(JwtBearerDefaults.AuthenticationScheme)
                .AddJwtBearer(o =>
                {
                    o.SaveToken = true;
                    o.RequireHttpsMetadata = false;
                    o.TokenValidationParameters = new()
                    {
                        ValidateIssuer = true,
                        ValidateAudience = true,
                        ValidateLifetime = true,
                        ValidateIssuerSigningKey = true,
                        ValidIssuer = issuer,
                        ValidAudience = audience,
                        IssuerSigningKey = key,
                        ClockSkew = TimeSpan.Zero,
                        // If your token adds roles as ClaimTypes.Role (recommended), keep:
                        RoleClaimType = ClaimTypes.Role
                        // If your token uses "role": "...", then use:
                        // RoleClaimType = "role"
                    };
                });

            services.AddAuthorization();

            // App services
            services.AddScoped<IAuthService, AuthService>();
            services.AddScoped<ILeaveService, LeaveService>();

            return services;
        }

        public static async Task SeedAsync(this IServiceProvider sp)
        {
            using var scope = sp.CreateScope();
            var ctx = scope.ServiceProvider.GetRequiredService<AppDbContext>();
            await ctx.Database.MigrateAsync();

            var roleMgr = scope.ServiceProvider.GetRequiredService<RoleManager<IdentityRole>>();
            foreach (var r in new[] { "Admin", "Employee" })
                if (!await roleMgr.RoleExistsAsync(r))
                    await roleMgr.CreateAsync(new IdentityRole(r));

            var userMgr = scope.ServiceProvider.GetRequiredService<UserManager<AppUser>>();

            async Task Ensure(string email, string role)
            {
                var u = await userMgr.FindByEmailAsync(email);
                if (u == null)
                {
                    u = new AppUser { UserName = email, Email = email, EmailConfirmed = true };
                    await userMgr.CreateAsync(u, "Pass@123");
                    await userMgr.AddToRoleAsync(u, role);
                }
            }

            await Ensure("admin@demo.com", "Admin");
            await Ensure("emp1@demo.com", "Employee");
            await Ensure("emp2@demo.com", "Employee");
        }
    }
}
