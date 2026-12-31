namespace AnimalClassifier.Controllers
{
    using AnimalClassifier.Core.Common.Models;
    using AnimalClassifier.Core.Recognitions;
    using AnimalClassifier.Core.Recognitions.History;
    using AnimalClassifier.Core.Recognitions.Search;
    using AnimalClassifier.Core.Recognitions.Search.Models;
    using AnimalClassifier.Extensions;
    using Microsoft.AspNetCore.Authorization;
    using Microsoft.AspNetCore.Mvc;
    using System.ComponentModel.DataAnnotations;

    /// <summary>
    /// The signed-in user's history: their recognitions but those they have
    /// cleared, and finding animals among its images.
    /// </summary>
    [Route("api/history")]
    [ApiController]
    [Authorize]
    public class HistoryController : ControllerBase
    {
        private readonly IRecognitionHistoryService historyService;
        private readonly IAnimalSearchService searchService;

        public HistoryController(IRecognitionHistoryService historyService, IAnimalSearchService searchService)
        {
            this.historyService = historyService;
            this.searchService = searchService;
        }

        /// <summary>
        /// One page of the history, most recent first.
        /// </summary>
        [HttpGet]
        public async Task<ActionResult<PagedResult<RecognitionDetails>>> GetHistory(
            [FromQuery, Range(1, int.MaxValue)] int page = 1,
            CancellationToken cancellationToken = default) =>
            Ok(await historyService.GetHistoryAsync(User.RequiredId(), page, cancellationToken));

        /// <summary>
        /// Clears the history. The recognitions are kept, so the statistics
        /// still count them, but they leave the history and the search, and
        /// their places and notes are forgotten.
        /// </summary>
        [HttpDelete]
        [ProducesResponseType(StatusCodes.Status204NoContent)]
        public async Task<IActionResult> ClearHistory()
        {
            await historyService.ClearHistoryAsync(User.RequiredId());

            return NoContent();
        }

        /// <summary>
        /// Answers 404 when nothing matches, which the search page shows as
        /// an empty result rather than as an error.
        /// </summary>
        [HttpGet("search")]
        public async Task<ActionResult<IReadOnlyList<AnimalSearchResult>>> Search([FromQuery] string? term, CancellationToken cancellationToken) =>
            Ok(await searchService.SearchAsync(User.RequiredId(), term, cancellationToken));
    }
}
