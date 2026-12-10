namespace AnimalClassifier.Tests.Identity
{
    using AnimalClassifier.Core.Identity;
    using AnimalClassifier.Core.Identity.Authentication;
    using AnimalClassifier.Core.Identity.Authentication.Models;
    using AnimalClassifier.Tests.Support;
    using Microsoft.Extensions.DependencyInjection;
    using Microsoft.Extensions.Options;
    using System.Buffers.Text;
    using System.Security.Claims;
    using System.Text.Json.Nodes;
    using static AnimalClassifier.Core.Identity.RoleConstants;

    /// <summary>
    /// The token a sign-in answers with, as a client reads it. The frontend
    /// takes the email and the expiry from it, so what it holds is as much a
    /// part of the API as any field.
    /// </summary>
    public class AccessTokenTests : ApiTest
    {
        // The parts of a token, in the order it is written.
        private const int Header = 0;
        private const int Payload = 1;

        public AccessTokenTests(ApiFactory factory)
            : base(factory)
        {
        }

        [Fact]
        public async Task Login_IssuesATokenSignedWithHmacSha256()
        {
            var account = await RegisterAsync();

            var header = Part((await LogInAsync(account)).Token, Header);

            Assert.Equal(["alg", "typ"], header.Select(field => field.Key).Order(StringComparer.Ordinal));
            Assert.Equal("HS256", (string?)header["alg"]);
            Assert.Equal("JWT", (string?)header["typ"]);
        }

        [Fact]
        public async Task Login_IssuesATokenWithTheseClaimsAlone()
        {
            var account = await RegisterAsync();
            var settings = Factory.Services.GetRequiredService<IOptions<JwtSettings>>().Value;

            var payload = Part((await LogInAsync(account)).Token, Payload);

            string[] claims = [ClaimTypes.NameIdentifier, ClaimTypes.Name, ClaimTypes.Email, "jti", "security_stamp", ClaimTypes.Role, "iss", "aud", "exp"];
            Assert.Equal(claims.Order(StringComparer.Ordinal), payload.Select(claim => claim.Key).Order(StringComparer.Ordinal));
            Assert.Equal(account.Id, (string?)payload[ClaimTypes.NameIdentifier]);
            Assert.Equal(account.Email, (string?)payload[ClaimTypes.Name]);
            Assert.Equal(account.Email, (string?)payload[ClaimTypes.Email]);
            Assert.Equal(User, (string?)payload[ClaimTypes.Role]);
            Assert.Equal(settings.Issuer, (string?)payload["iss"]);
            Assert.Equal(settings.Audience, (string?)payload["aud"]);
            Assert.True(Guid.TryParse((string?)payload["jti"], out _));
        }

        // To the second, as the token's own expiry is written.
        [Fact]
        public async Task Login_AnswersWithTheTokensExpiry()
        {
            var account = await RegisterAsync();

            var login = await LogInAsync(account);
            var expiry = (long)Part(login.Token, Payload)["exp"]!;

            Assert.Equal(DateTimeOffset.FromUnixTimeSeconds(expiry).UtcDateTime, login.Expiration);
        }

        // One role alone is written as a string.
        [Fact]
        public async Task Login_AsAnAdministrator_ListsEachRole()
        {
            var account = await RegisterAsync();
            await MakeAdministratorAsync(account.Id);

            var roles = Part((await LogInAsync(account)).Token, Payload)[ClaimTypes.Role]!.AsArray();

            Assert.Equal([Admin, User], roles.Select(role => (string?)role).Order(StringComparer.Ordinal));
        }

        private async Task<LoginResponse> LogInAsync(AccountProfile account) =>
            await ReadAsync<LoginResponse>(await LogInAsync(account.Email));

        /// <summary>
        /// One of the token's parts, decoded from base64url.
        /// </summary>
        private static JsonObject Part(string token, int index) =>
            JsonNode.Parse(Base64Url.DecodeFromChars(token.Split('.')[index]))!.AsObject();
    }
}
