namespace AnimalClassifier.Controllers
{
    using AnimalClassifier.Core.Recognitions.History;
    using AnimalClassifier.Core.Recognitions.Uploads;
    using AnimalClassifier.Extensions;
    using AnimalClassifier.RateLimiting;
    using Microsoft.AspNetCore.Authorization;
    using Microsoft.AspNetCore.Mvc;
    using Microsoft.AspNetCore.RateLimiting;

    /// <summary>
    /// A signed-in user's recognitions: made by uploading an image or a
    /// video, read back, and deleted. What is said of one, what it found and
    /// what it earned live with the feedback, the collection and the
    /// achievements.
    /// </summary>
    [Route("api/recognitions")]
    [ApiController]
    [Authorize]
    public class RecognitionsController : ControllerBase
    {
        private readonly IUploadService uploadService;
        private readonly IRecognitionHistoryService historyService;

        public RecognitionsController(IUploadService uploadService, IRecognitionHistoryService historyService)
        {
            this.uploadService = uploadService;
            this.historyService = historyService;
        }

        [HttpPost("images")]
        [Consumes("multipart/form-data")]
        [RequestSizeLimit(UploadValidator.MaxRequestSize)]
        [EnableRateLimiting(RateLimitPolicies.Upload)]
        public async Task<IActionResult> UploadImage([FromForm] IFormFile file, CancellationToken cancellationToken)
        {
            var result = await uploadService.UploadImageAsync(User.RequiredId(), file.ToUploadedFile(), cancellationToken);

            return CreatedAtAction(nameof(GetRecognition), new { id = result.Id }, result);
        }

        [HttpPost("videos")]
        [Consumes("multipart/form-data")]
        [RequestSizeLimit(UploadValidator.MaxRequestSize)]
        [EnableRateLimiting(RateLimitPolicies.Upload)]
        public async Task<IActionResult> UploadVideo([FromForm] IFormFile file, CancellationToken cancellationToken)
        {
            var result = await uploadService.UploadVideoAsync(User.RequiredId(), file.ToUploadedFile(), cancellationToken);

            return CreatedAtAction(nameof(GetRecognition), new { id = result.Id }, result);
        }

        /// <summary>
        /// One of the signed-in user's recognitions, image or video, cleared
        /// or not, which an upload's answer points to.
        /// </summary>
        [HttpGet("{id:int}")]
        public async Task<IActionResult> GetRecognition(int id, CancellationToken cancellationToken) =>
            Ok(await historyService.GetRecognitionAsync(User.RequiredId(), id, cancellationToken));

        /// <summary>
        /// Deletes one of the signed-in user's recognitions, image or video,
        /// for good: its file and any feedback on it go too, and the
        /// statistics and the collection no longer count it.
        /// </summary>
        [HttpDelete("{id:int}")]
        public async Task<IActionResult> DeleteRecognition(int id)
        {
            await historyService.DeleteRecognitionAsync(User.RequiredId(), id);

            return NoContent();
        }
    }
}
