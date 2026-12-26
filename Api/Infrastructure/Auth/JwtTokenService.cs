using System.IdentityModel.Tokens.Jwt;
using System.Security.Claims;
using System.Text;
using FrotaApi.Domain.Entity;
using Microsoft.IdentityModel.Tokens;

namespace FrotaApi.Infrastructure.Auth
{
    public record JwtOptions(string Key, string Issuer, string Audience);

    public class JwtTokenService(JwtOptions options)
    {
        public string GerarToken(Administrator administrator)
        {
            var securityKey = new SymmetricSecurityKey(Encoding.UTF8.GetBytes(options.Key));
            var credentials = new SigningCredentials(securityKey, SecurityAlgorithms.HmacSha256);

            var claims = new List<Claim>
            {
                new("Email", administrator.Email),
                new("Profile", administrator.Profile.ToString()),
                new(ClaimTypes.Role, administrator.Profile.ToString())
            };

            var token = new JwtSecurityToken(
                issuer: options.Issuer,
                audience: options.Audience,
                claims: claims,
                expires: DateTime.UtcNow.AddMinutes(30),
                signingCredentials: credentials);

            return new JwtSecurityTokenHandler().WriteToken(token);
        }
    }
}
