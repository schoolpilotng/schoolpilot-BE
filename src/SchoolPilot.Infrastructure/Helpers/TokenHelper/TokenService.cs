using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.Logging;
using Microsoft.IdentityModel.Tokens;
using SchoolPilot.Common.Constants;
using SchoolPilot.Common.Enums;
using SchoolPilot.Data.Context;
using SchoolPilot.Data.Entities;
using SchoolPilot.Infrastructure.Interfaces;
using System.IdentityModel.Tokens.Jwt;
using System.Security.Claims;
using System.Security.Cryptography;
using System.Text;

namespace SchoolPilot.Infrastructure.Helpers.TokenHelper
{
    public class TokenService : ITokenService
    {
        private readonly SymmetricSecurityKey _secretKey;
        private readonly string? _validIssuer;
        private readonly string? _validAudience;
        private readonly double _expires;
        private readonly ILogger<TokenService> _logger;
        private readonly ReadSchoolPilotContext _readContext;

        public TokenService(IConfiguration configuration, ILogger<TokenService> logger, ReadSchoolPilotContext context)
        {
            _logger = logger;
            var jwtSettings = configuration.GetSection("JwtSettings").Get<JwtSettings>();
            if (jwtSettings == null || string.IsNullOrEmpty(jwtSettings.Key))
            {
                throw new InvalidOperationException("JWT secret key is not configured.");
            }

            _secretKey = new SymmetricSecurityKey(Encoding.UTF8.GetBytes(jwtSettings.Key));
            _validIssuer = jwtSettings.ValidIssuer;
            _validAudience = jwtSettings.ValidAudience;
            _expires = jwtSettings.Expires;
            _readContext = context;
        }

        public async Task<string> GenerateToken(User user)
        {
            var signingCredentials = new SigningCredentials(_secretKey, SecurityAlgorithms.HmacSha256);
            var claims = await GetClaims(user);
            var tokenOptions = GenerateTokenOptions(signingCredentials, claims);
            return await Task.FromResult(new JwtSecurityTokenHandler().WriteToken(tokenOptions));
        }

        public string GenerateRefreshToken()
        {
            var randomNumber = new byte[64];
            using var rng = RandomNumberGenerator.Create();
            rng.GetBytes(randomNumber);
            return Convert.ToBase64String(randomNumber);
        }

        private async Task<List<Claim>> GetClaims(User user)
        {
            if (user == null)
            {
                throw new ArgumentNullException(nameof(user));
            }

            var authTime = DateTimeOffset.UtcNow.ToUnixTimeSeconds();

            var affiliationRoles = await _readContext.UserAffiliationRoles
                .Include(r => r.UserAffiliation)
                .Where(r => r.UserAffiliation.UserId == user.Id)
                .Select(r => r.Role)
                .Distinct()
                .ToListAsync();

            var allRoles = affiliationRoles
                .Append(user.Role)
                .Distinct()
                .ToList();

            var claims = new List<Claim>
            {
                new Claim(JwtRegisteredClaimNames.NameId, user.Id.ToString()),
                new Claim(JwtRegisteredClaimNames.Sub, user.LoginId?.ToString() ?? string.Empty),
                new Claim(JwtRegisteredClaimNames.AuthTime, authTime.ToString()),
                new Claim(JwtRegisteredClaimNames.GivenName, user.FirstName ?? string.Empty),
                new Claim(JwtRegisteredClaimNames.FamilyName, user.LastName ?? string.Empty),
                new Claim(JwtRegisteredClaimNames.Email, user.Email ?? string.Empty),
                new Claim("must_change_password", user.MustChangePassword ? "true" : "false"),
                new Claim("client_id", "school-pilot-frontend"),
                new Claim("scope", "trusted"),
                new Claim("subs", user.LoginId?.ToString() ?? string.Empty),
                new Claim(ClaimTypes.NameIdentifier, user.Id.ToString()),

                new Claim("role", user.Role.ToString()),

                new Claim("has_affiliation", (await HasAnyAffiliationAsync(user.Id)).ToString().ToLowerInvariant()),
            };

            foreach (var role in allRoles)
            {
                claims.Add(new Claim(ClaimTypes.Role, role.ToString()));
            }

            var currentAffiliation = await _readContext.UserAffiliations
                .Include(a => a.Roles)
                .FirstOrDefaultAsync(a => a.UserId == user.Id && a.Status == UserStatus.Active);

            if (currentAffiliation != null)
            {
                claims.Add(new Claim("current_affiliation_id", currentAffiliation.Id.ToString()));

                if (currentAffiliation.AccountId != Guid.Empty)
                {
                    claims.Add(new Claim("account_id", currentAffiliation.AccountId.ToString()));
                }

                if (currentAffiliation.SchoolId.HasValue)
                {
                    claims.Add(new Claim("current_school_id", currentAffiliation.SchoolId.Value.ToString()));
                }
            }

            return claims;
        }

        private async Task<bool> HasAnyAffiliationAsync(Guid userId)
        {
            return await _readContext.UserAffiliations
                .AnyAsync(a => a.UserId == userId && a.Status == UserStatus.Active);
        }

        private JwtSecurityToken GenerateTokenOptions(SigningCredentials signingCredentials, List<Claim> claims)
        {
            return new JwtSecurityToken(
                issuer: _validIssuer,
                audience: _validAudience,
                claims: claims,
                expires: DateTime.UtcNow.AddMinutes(_expires),
                signingCredentials: signingCredentials
            );
        }
    }
}