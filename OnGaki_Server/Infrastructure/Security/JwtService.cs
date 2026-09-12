using Microsoft.Extensions.Options;
using Microsoft.IdentityModel.Tokens;
using OnGaki_Server.Infrastructure.Persistence;
using System.IdentityModel.Tokens.Jwt;
using System.Security.Claims;
using System.Text;

namespace OnGaki_Server.Infrastructure.Security
{
    public class JwtService(IOptions<AuthSettings> options)
    {
        public string GenerateToken(User user)
        {
            var claims = new List<Claim>
            {
                new Claim("id", user.Id.ToString()),
                new Claim("email", user.Email),
                new Claim("phone", user.Phone),
                new Claim("username", user.Username),
                new Claim("roleId", user.RoleId.ToString()),
                new Claim("countryCode", user.CountryCode),
                new Claim("avatarPath", user.AvatarPath)
            };
            var jwtToken = new JwtSecurityToken(
                expires: DateTime.UtcNow.Add(TimeSpan.FromDays(14)),
                claims: claims,
                signingCredentials: new SigningCredentials(
                    new SymmetricSecurityKey(Encoding.UTF8.GetBytes(options.Value.SecretKey)),
                    SecurityAlgorithms.HmacSha256));

            return new JwtSecurityTokenHandler().WriteToken(jwtToken);
        }
    }
}
