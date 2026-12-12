namespace AnimalClassifier.Tests.Hosting
{
    using Microsoft.AspNetCore.Mvc;

    /// <summary>
    /// A controller someone forgot to say who may call, which only the test
    /// that asks for it adds to the app.
    /// </summary>
    [Route(Route)]
    [ApiController]
    public class UnmarkedController : ControllerBase
    {
        public const string Route = "api/unmarked";

        [HttpGet]
        public IActionResult Get() => Ok();
    }
}
