namespace AnimalClassifier.Controllers
{
    using AnimalClassifier.Core.Recognitions.History;
    using AnimalClassifier.Core.Recognitions.Uploads;
    using AnimalClassifier.Extensions;
    using AnimalClassifier.RateLimiting;
    using Microsoft.AspNetCore.Authorization;
    using Microsoft.AspNetCore.Mvc;
    using Microsoft.AspNetCore.RateLimiting;
    using System.ComponentModel.DataAnnotations;

    /// <summary>
    /// A signed-in user's uploads, and the history of what was recognised in
    /// them.
    /// </summary>
    [Route("api/[controller]")]
    [ApiController]
    [Authorize]
    public class UploadController : ControllerBase
    {
        private readonly IUploadService uploadService;
        private readonly IRecognitionHistoryService historyService;

        public UploadController(IUploadService uploadService, IRecognitionHistoryService historyService)
        {
            this.uploadService = uploadService;
            this.historyService = historyService;
        }

        [HttpPost("image")]
        [Consumes("multipart/form-data")]
        [RequestSizeLimit(UploadValidator.MaxRequestSize)]
        [EnableRateLimiting(RateLimitPolicies.Upload)]
        public async Task<IActionResult> UploadImage([FromForm] IFormFile formFile, CancellationToken cancellationToken)
        {
            var result = await uploadService.UploadImageAsync(User.RequiredId(), formFile.ToUploadedFile(), cancellationToken);

            return CreatedAtAction(nameof(GetRecognition), new { id = result.Id }, result);
        }

        [HttpPost("video")]
        [Consumes("multipart/form-data")]
        [RequestSizeLimit(UploadValidator.MaxRequestSize)]
        [EnableRateLimiting(RateLimitPolicies.Upload)]
        public async Task<IActionResult> UploadVideo([FromForm] IFormFile videoFile, CancellationToken cancellationToken)
        {
            var result = await uploadService.UploadVideoAsync(User.RequiredId(), videoFile.ToUploadedFile(), cancellationToken);

            return CreatedAtAction(nameof(GetRecognition), new { id = result.Id }, result);
        }

        /// <summary>
        /// One page of the signed-in user's own recognitions, most recent
        /// first.
        /// </summary>
        [HttpGet("history")]
        public async Task<IActionResult> GetHistory(
            [FromQuery, Range(1, int.MaxValue)] int page = 1,
            CancellationToken cancellationToken = default) =>
            Ok(await historyService.GetHistoryAsync(User.RequiredId(), page, cancellationToken));

        /// <summary>
        /// Clears the signed-in user's history. The recognitions are kept, so
        /// the statistics still count them, but they leave the history and
        /// the search.
        /// </summary>
        [HttpDelete("history")]
        public async Task<IActionResult> ClearHistory()
        {
            await historyService.ClearHistoryAsync(User.RequiredId());

            return NoContent();
        }

        /// <summary>
        /// One of the signed-in user's recognitions, image or video, which an
        /// upload's answer points to.
        /// </summary>
        [HttpGet("{id}")]
        public async Task<IActionResult> GetRecognition(int id, CancellationToken cancellationToken) =>
            Ok(await historyService.GetRecognitionAsync(User.RequiredId(), id, cancellationToken));

        /// <summary>
        /// Deletes one of the signed-in user's recognitions, image or video,
        /// for good: its file and any feedback on it go too, and the
        /// statistics and the collection no longer count it.
        /// </summary>
        [HttpDelete("{id}")]
        public async Task<IActionResult> DeleteRecognition(int id)
        {
            await historyService.DeleteRecognitionAsync(User.RequiredId(), id);

            return NoContent();
        }
    }
}
