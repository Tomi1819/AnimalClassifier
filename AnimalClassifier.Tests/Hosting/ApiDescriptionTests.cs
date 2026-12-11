namespace AnimalClassifier.Tests.Hosting
{
    using AnimalClassifier.Tests.Support;
    using Microsoft.AspNetCore.OpenApi;
    using Microsoft.Extensions.DependencyInjection;
    using System.Net;

    /// <summary>
    /// The API's OpenAPI description, which the app serves only in
    /// Development. The tests run elsewhere, so they read it as the app
    /// builds it rather than over HTTP.
    /// </summary>
    public class ApiDescriptionTests : ApiTest
    {
        private const string DocumentName = "v1";

        public ApiDescriptionTests(ApiFactory factory)
            : base(factory)
        {
        }

        [Fact]
        public async Task OutsideDevelopment_TheDescriptionIsNotServed()
        {
            var response = await Factory.CreateClient().GetAsync($"/openapi/{DocumentName}.json");

            Assert.Equal(HttpStatusCode.NotFound, response.StatusCode);
        }

        // Read from the controllers, so that a create or a delete told apart
        // only by its status is described with that status, not with 200.
        [Theory]
        [InlineData("/api/recognitions/images", "POST", "201")]
        [InlineData("/api/recognitions/{id}", "GET", "200")]
        [InlineData("/api/recognitions/{id}", "DELETE", "204")]
        [InlineData("/api/auth/register", "POST", "201")]
        public async Task EachRoute_IsDescribedWithWhatItAnswers(string path, string method, string status)
        {
            var document = await Factory.Services
                .GetRequiredKeyedService<IOpenApiDocumentProvider>(DocumentName)
                .GetOpenApiDocumentAsync(TestContext.Current.CancellationToken);

            var operation = document.Paths[path].Operations![new HttpMethod(method)];

            Assert.Equal(status, Assert.Single(operation.Responses!).Key);
        }
    }
}
