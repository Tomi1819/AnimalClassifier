namespace AnimalClassifier.Core.Identity.Authentication
{
    using AnimalClassifier.Core.Data.Entities;
    using AnimalClassifier.Core.Identity.Authentication.Models;
    using Microsoft.AspNetCore.Identity;
    using Microsoft.Extensions.Options;
    using Microsoft.IdentityModel.JsonWebTokens;
    using Microsoft.IdentityModel.Tokens;
    using System.Security.Claims;

    public class AccessTokenIssuer : IAccessTokenIssuer
    {
        // The handler JwtBearer validates tokens with. Each claim keeps the
        // name given here, which is the one the frontend reads, and the only
        // time written is the expiry.
        private static readonly JsonWebTokenHandler TokenHandler = new() { SetDefaultTimesOnTokenCreation = false };

        private readonly UserManager<ApplicationUser> userManager;
        private readonly JwtSettings jwtSettings;
        private readonly TimeProvider timeProvider;

        public AccessTokenIssuer(UserManager<ApplicationUser> userManager,
                                 IOptions<JwtSettings> jwtOptions,
                                 TimeProvider timeProvider)
        {
            this.userManager = userManager;
            this.jwtSettings = jwtOptions.Value;
            this.timeProvider = timeProvider;
        }

        public Task<LoginResponse> IssueAsync(ApplicationUser user) =>
            CreateAsync(user, timeProvider.GetUtcNow().UtcDateTime.AddHours(jwtSettings.ExpirationHours));

        public Task<LoginResponse> ReissueAsync(ApplicationUser user, DateTime expiration) =>
            CreateAsync(user, expiration);

        private async Task<LoginResponse> CreateAsync(ApplicationUser user, DateTime expiration)
        {
            var roles = await userManager.GetRolesAsync(user);

            var claims = new List<Claim>
            {
                new(ClaimTypes.NameIdentifier, user.Id),
                new(ClaimTypes.Name, user.UserName ?? string.Empty),
                new(ClaimTypes.Email, user.Email ?? string.Empty),
                new(JwtRegisteredClaimNames.Jti, Guid.NewGuid().ToString()),
                new(SecurityStampClaim.Type, SecurityStampClaim.From(await userManager.GetSecurityStampAsync(user)))
            };

            claims.AddRange(roles.Select(role => new Claim(ClaimTypes.Role, role)));

            // The token holds its expiry in whole seconds, and the client is
            // told the same time.
            var expires = DateTimeOffset.FromUnixTimeSeconds(EpochTime.GetIntDate(expiration)).UtcDateTime;

            var token = TokenHandler.CreateToken(new SecurityTokenDescriptor
            {
                Issuer = jwtSettings.Issuer,
                Audience = jwtSettings.Audience,
                Expires = expires,
                Subject = new ClaimsIdentity(claims),
                SigningCredentials = new SigningCredentials(jwtSettings.CreateSigningKey(), SecurityAlgorithms.HmacSha256)
            });

            return new LoginResponse
            {
                Token = token,
                Expiration = expires,
                Roles = roles.ToList()
            };
        }
    }
}
