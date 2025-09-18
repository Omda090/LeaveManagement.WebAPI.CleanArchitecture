using LeaveMgmt.Domain.Entities;
using Microsoft.AspNetCore.Identity;
using Microsoft.Extensions.Configuration;
using Microsoft.IdentityModel.Tokens;
using System;
using System.Collections.Generic;
using System.IdentityModel.Tokens.Jwt;
using System.Linq;
using System.Security.Claims;
using System.Text;
using System.Threading.Tasks;
using static LeaveMgmt.Application.Interfaces.Abstractions;

namespace LeaveMgmt.Infrastructure.Services
{
    public class AuthService : IAuthService
    {
        private readonly UserManager<AppUser> _userMgr;
        private readonly IConfiguration _cfg;

        public AuthService(UserManager<AppUser> userMgr, IConfiguration cfg)
        {
            _userMgr = userMgr; _cfg = cfg;
        }

        public async Task<(string token, string email, string role)> LoginAsync(string email, string password, CancellationToken ct = default)
        {
            var user = await _userMgr.FindByEmailAsync(email);
            if (user == null || !await _userMgr.CheckPasswordAsync(user, password))
                throw new UnauthorizedAccessException("Invalid credentials");

            var roles = await _userMgr.GetRolesAsync(user);
            var primaryRole = roles.FirstOrDefault() ?? "Employee";

            var claims = new List<Claim>
            {
                new(ClaimTypes.NameIdentifier, user.Id),
                new(ClaimTypes.Name, user.UserName ?? user.Email!),
                new(ClaimTypes.Email, user.Email!),
                new(ClaimTypes.Role, primaryRole)
            };

            var key = new SymmetricSecurityKey(Encoding.UTF8.GetBytes(_cfg["Jwt:Key"]!));
            var creds = new SigningCredentials(key, SecurityAlgorithms.HmacSha256);

            var issuer = _cfg["Jwt:ValidIssuer"];
            var audience = _cfg["Jwt:ValidAudience"];
            var minutes = _cfg.GetValue<int>("Jwt:expireInMinutes", 60);

            var jwt = new JwtSecurityToken(
                issuer: issuer,
                audience: audience,
                claims: claims,
                notBefore: DateTime.UtcNow,
                expires: DateTime.UtcNow.AddMinutes(minutes),
                signingCredentials: creds);

            var token = new JwtSecurityTokenHandler().WriteToken(jwt);
            return (token, user.Email!, primaryRole);
        }
    }
}
