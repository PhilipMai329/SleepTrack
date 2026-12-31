using System.Security.Claims;
using Microsoft.IdentityModel.JsonWebTokens;
using Microsoft.IdentityModel.Tokens;
using Sleeptrack.Models;

namespace Sleeptrack.Services
{
    /// <summary>Création des jetons JWT.</summary>
    public class JwtTokenService : ITokenService
    {
        private readonly JwtOptions _options;

        public JwtTokenService(JwtOptions options)
        {
            _options = options;
        }

        public AccessToken CreateToken(User user)
        {
            var expiresAt = DateTime.UtcNow.AddMinutes(_options.LifetimeMinutes);
            var descriptor = new SecurityTokenDescriptor
            {
                Issuer = _options.Issuer,
                Audience = _options.Audience,
                Expires = expiresAt,
                Subject = new ClaimsIdentity(
                [
                    new Claim(JwtRegisteredClaimNames.Sub, user.Id!),
                    new Claim(JwtRegisteredClaimNames.Email, user.Email),
                    new Claim(SleeptrackClaims.Role, user.Role),
                    new Claim(SleeptrackClaims.SecurityStamp, user.SecurityStamp ?? ""),
                    new Claim(JwtRegisteredClaimNames.Jti, Guid.NewGuid().ToString("N"))
                ]),
                SigningCredentials = new SigningCredentials(_options.SigningKey, SecurityAlgorithms.HmacSha256)
            };

            return new AccessToken(new JsonWebTokenHandler().CreateToken(descriptor), expiresAt);
        }
    }
}
