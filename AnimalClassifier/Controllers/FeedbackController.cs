namespace AnimalClassifier.Controllers
{
    using AnimalClassifier.Core.Common.Models;
    using AnimalClassifier.Core.Recognitions;
    using AnimalClassifier.Core.Recognitions.Feedback;
    using AnimalClassifier.Core.Recognitions.Feedback.Models;
    using AnimalClassifier.Extensions;
    using Microsoft.AspNetCore.Authorization;
    using Microsoft.AspNetCore.Mvc;
    using System.ComponentModel.DataAnnotations;

    /// <summary>
    /// What a signed-in user says of the animals recognised in their images,
    /// each said of one recognition, and the animals they can name.
    /// </summary>
    [Route("api")]
    [ApiController]
    [Authorize]
    public class FeedbackController : ControllerBase
    {
        private readonly IFeedbackService feedbackService;

        public FeedbackController(IFeedbackService feedbackService)
        {
            this.feedbackService = feedbackService;
        }

        /// <summary>
        /// One page of the recognitions the user has given feedback on, most
        /// recently given first.
        /// </summary>
        [HttpGet("feedback")]
        public async Task<ActionResult<PagedResult<RecognitionDetails>>> GetFeedback(
            [FromQuery, Range(1, int.MaxValue)] int page = 1,
            CancellationToken cancellationToken = default) =>
            Ok(await feedbackService.GetFeedbackAsync(User.RequiredId(), page, cancellationToken));

        /// <summary>
        /// The animals the model knows, which a correction names one of,
        /// alphabetically.
        /// </summary>
        [HttpGet("animals")]
        public ActionResult<IReadOnlyList<string>> GetKnownAnimals() =>
            Ok(feedbackService.GetKnownAnimals());

        /// <summary>
        /// Gives feedback on one of the user's image recognitions, in place of
        /// any they gave before, and answers with it as it is kept.
        /// </summary>
        [HttpPut("recognitions/{recognitionId:int}/feedback")]
        public async Task<ActionResult<FeedbackDetails>> GiveFeedback(int recognitionId, [FromBody] FeedbackRequest request, CancellationToken cancellationToken) =>
            Ok(await feedbackService.GiveFeedbackAsync(User.RequiredId(), recognitionId, request, cancellationToken));

        [HttpDelete("recognitions/{recognitionId:int}/feedback")]
        [ProducesResponseType(StatusCodes.Status204NoContent)]
        public async Task<IActionResult> WithdrawFeedback(int recognitionId)
        {
            await feedbackService.WithdrawFeedbackAsync(User.RequiredId(), recognitionId);

            return NoContent();
        }
    }
}
