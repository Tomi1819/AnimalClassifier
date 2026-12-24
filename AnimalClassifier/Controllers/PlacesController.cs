namespace AnimalClassifier.Controllers
{
    using AnimalClassifier.Core.Recognitions;
    using AnimalClassifier.Core.Recognitions.Places;
    using AnimalClassifier.Core.Recognitions.Places.Models;
    using AnimalClassifier.Extensions;
    using Microsoft.AspNetCore.Authorization;
    using Microsoft.AspNetCore.Mvc;

    /// <summary>
    /// Where the signed-in user found the animal of one of their
    /// recognitions, image or video. Every answer that shows them the
    /// recognition shows its place too.
    /// </summary>
    [Route("api/recognitions/{recognitionId:int}/place")]
    [ApiController]
    [Authorize]
    public class PlacesController : ControllerBase
    {
        private readonly IPlaceService placeService;

        public PlacesController(IPlaceService placeService)
        {
            this.placeService = placeService;
        }

        /// <summary>
        /// Says where the animal was found, in place of wherever was said
        /// before, and answers with the place as it is kept.
        /// </summary>
        [HttpPut]
        public async Task<ActionResult<PlaceDetails>> SetPlace(int recognitionId, [FromBody] PlaceRequest request) =>
            Ok(await placeService.SetPlaceAsync(User.RequiredId(), recognitionId, request));

        [HttpDelete]
        [ProducesResponseType(StatusCodes.Status204NoContent)]
        public async Task<IActionResult> RemovePlace(int recognitionId)
        {
            await placeService.RemovePlaceAsync(User.RequiredId(), recognitionId);

            return NoContent();
        }
    }
}
