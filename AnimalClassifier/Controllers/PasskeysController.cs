namespace AnimalClassifier.Controllers
{
    using AnimalClassifier.Core.Identity.Passkeys;
    using AnimalClassifier.Core.Identity.Passkeys.Models;
    using AnimalClassifier.Extensions;
    using Microsoft.AspNetCore.Authorization;
    using Microsoft.AspNetCore.Mvc;

    /// <summary>
    /// A user's own passkeys. Registering one is a change to the account that
    /// owns it, so all of this is for a caller who is already signed in;
    /// signing in with a passkey lives on the auth controller.
    /// </summary>
    [Route("api/passkeys")]
    [ApiController]
    [Authorize]
    public class PasskeysController : ControllerBase
    {
        private readonly IPasskeyService passkeyService;

        public PasskeysController(IPasskeyService passkeyService)
        {
            this.passkeyService = passkeyService;
        }

        [HttpGet]
        public async Task<ActionResult<IEnumerable<PasskeySummary>>> GetPasskeys() =>
            Ok(await passkeyService.GetPasskeysAsync(User.RequiredId()));

        /// <summary>
        /// Takes the account's password, since a passkey outlasts the session
        /// that adds it.
        /// </summary>
        [HttpPost("options")]
        public async Task<ActionResult<PasskeyOptionsResponse>> CreateOptions([FromBody] PasskeyRegistrationOptionsRequest request) =>
            Ok(await passkeyService.CreateRegistrationOptionsAsync(User.RequiredId(), request));

        /// <summary>
        /// Answers with the passkey as the account now lists it. No address
        /// serves one passkey alone, so the answer points nowhere.
        /// </summary>
        [HttpPost]
        [ProducesResponseType<PasskeySummary>(StatusCodes.Status201Created)]
        public async Task<ActionResult<PasskeySummary>> Register([FromBody] PasskeyRegistrationRequest request) =>
            StatusCode(StatusCodes.Status201Created, await passkeyService.RegisterAsync(User.RequiredId(), request));

        [HttpDelete("{id}")]
        [ProducesResponseType(StatusCodes.Status204NoContent)]
        public async Task<IActionResult> Remove(string id)
        {
            await passkeyService.RemoveAsync(User.RequiredId(), id);

            return NoContent();
        }
    }
}
