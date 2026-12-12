namespace AnimalClassifier.Tests.Hosting
{
    using AnimalClassifier.Tests.Support;
    using Microsoft.AspNetCore.Authorization;
    using Microsoft.AspNetCore.Mvc.Testing;
    using Microsoft.AspNetCore.Routing;
    using Microsoft.AspNetCore.TestHost;
    using Microsoft.Extensions.DependencyInjection;
    using System.Net;

    /// <summary>
    /// Which endpoints answer a caller without a session.
    /// </summary>
    public class EndpointAccessTests : ApiTest
    {
        // Adding to these is a decision: whatever is here, anyone on the
        // internet can call.
        private static readonly string[] PublicRoutes =
        [
            "/api/health",
            "api/auth/confirm-email",
            "api/auth/forgot-password",
            "api/auth/login",
            "api/auth/passkey/login",
            "api/auth/passkey/options",
            "api/auth/register",
            "api/auth/reset-password",
            "api/media/{token}"
        ];

        public EndpointAccessTests(ApiFactory factory)
            : base(factory)
        {
        }

        [Fact]
        public void OnlyTheKnownRoutes_AnswerWithoutASession()
        {
            var publicRoutes = Factory.Services.GetRequiredService<EndpointDataSource>().Endpoints
                .OfType<RouteEndpoint>()
                .Where(endpoint => endpoint.Metadata.GetMetadata<IAuthorizeData>() is null
                    || endpoint.Metadata.GetMetadata<IAllowAnonymous>() is not null)
                .Select(endpoint => endpoint.RoutePattern.RawText!)
                .Order(StringComparer.Ordinal);

            Assert.Equal(PublicRoutes, publicRoutes);
        }

        [Fact]
        public async Task AControllerThatSaysNothingOfAccess_AsksForASession()
        {
            using var app = Factory.WithWebHostBuilder(builder => builder.ConfigureTestServices(services =>
                services.AddControllers().AddApplicationPart(typeof(UnmarkedController).Assembly)));

            var response = await app.CreateClient().GetAsync(UnmarkedController.Route);

            Assert.Equal(HttpStatusCode.Unauthorized, response.StatusCode);
        }
    }
}
