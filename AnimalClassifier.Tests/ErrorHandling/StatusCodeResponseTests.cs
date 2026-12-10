namespace AnimalClassifier.Tests.ErrorHandling
{
    using AnimalClassifier.Core.Common.Models;
    using AnimalClassifier.ErrorHandling;
    using AnimalClassifier.Tests.Support;
    using System.Net;
    using System.Net.Http.Json;
    using System.Text;

    /// <summary>
    /// The failures ASP.NET Core answers itself, before any controller runs,
    /// in the shape every other failure has.
    /// </summary>
    public class StatusCodeResponseTests : ApiTest
    {
        public StatusCodeResponseTests(ApiFactory factory)
            : base(factory)
        {
        }

        [Fact]
        public async Task ARequestWithoutASession_IsToldToSignIn()
        {
            var response = await Factory.CreateClient().GetAsync("/api/upload/history");

            await AssertMessageAsync(response, HttpStatusCode.Unauthorized, ErrorMessages.NotSignedIn);
        }

        [Fact]
        public async Task ARequestForWhatOnlyAnAdministratorMayDo_IsForbidden()
        {
            var user = await SignInAsync((await RegisterAsync()).Email);

            var response = await user.GetAsync("/api/admin/users");

            await AssertMessageAsync(response, HttpStatusCode.Forbidden, ErrorMessages.Forbidden);
        }

        [Fact]
        public async Task AnAddressTheApiDoesNotServe_IsNotFound()
        {
            var response = await Factory.CreateClient().GetAsync("/api/nothing-here");

            await AssertMessageAsync(response, HttpStatusCode.NotFound, ErrorMessages.NotFound);
        }

        [Fact]
        public async Task AMethodTheAddressDoesNotTake_IsNotAllowed()
        {
            var response = await Factory.CreateClient().GetAsync("/api/auth/login");

            await AssertMessageAsync(response, HttpStatusCode.MethodNotAllowed, ErrorMessages.MethodNotAllowed);
        }

        [Fact]
        public async Task ABodyOfATypeTheAddressDoesNotRead_IsUnsupported()
        {
            var response = await Factory.CreateClient().PostAsync(
                "/api/auth/login", new StringContent("{}", Encoding.UTF8, "text/plain"));

            await AssertMessageAsync(response, HttpStatusCode.UnsupportedMediaType, ErrorMessages.UnsupportedMediaType);
        }

        private static async Task AssertMessageAsync(HttpResponseMessage response, HttpStatusCode statusCode, string message)
        {
            Assert.Equal(statusCode, response.StatusCode);
            Assert.Equal(message, (await response.Content.ReadFromJsonAsync<MessageResponse>())!.Message);
        }
    }
}
