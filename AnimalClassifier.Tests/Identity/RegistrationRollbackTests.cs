namespace AnimalClassifier.Tests.Identity
{
    using AnimalClassifier.Core.Data.Entities;
    using AnimalClassifier.Tests.Support;
    using Microsoft.AspNetCore.Identity;
    using Microsoft.Extensions.DependencyInjection;
    using System.Net;
    using static AnimalClassifier.Core.Identity.RoleConstants;

    /// <summary>
    /// Registering when the account cannot be given the role every account
    /// has. The role is removed for it, which would fail every registration
    /// after, so these tests have a database of their own.
    /// </summary>
    public class RegistrationRollbackTests : ApiTest
    {
        public RegistrationRollbackTests(ApiFactory factory)
            : base(factory)
        {
        }

        [Fact]
        public async Task Register_WhenTheAccountCannotBeGivenItsRole_LeavesNoAccount()
        {
            var email = UniqueEmail();
            await RemoveRoleAsync(User);

            var response = await RegisterAsync(email, Password);

            Assert.Equal(HttpStatusCode.InternalServerError, response.StatusCode);

            await using var scope = Factory.Services.CreateAsyncScope();
            var userManager = scope.ServiceProvider.GetRequiredService<UserManager<ApplicationUser>>();
            Assert.Null(await userManager.FindByEmailAsync(email));
        }

        private async Task RemoveRoleAsync(string name)
        {
            await using var scope = Factory.Services.CreateAsyncScope();
            var roleManager = scope.ServiceProvider.GetRequiredService<RoleManager<IdentityRole>>();

            var role = await roleManager.FindByNameAsync(name);
            Assert.NotNull(role);
            Assert.True((await roleManager.DeleteAsync(role)).Succeeded);
        }
    }
}
