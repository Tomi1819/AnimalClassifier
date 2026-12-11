namespace AnimalClassifier.Controllers
{
    using AnimalClassifier.Core.Recognitions.Collection;
    using AnimalClassifier.Core.Recognitions.Collection.Models;
    using AnimalClassifier.Extensions;
    using Microsoft.AspNetCore.Authorization;
    using Microsoft.AspNetCore.Mvc;

    /// <summary>
    /// The animals the model knows, and which of them the signed-in user has
    /// found.
    /// </summary>
    [Route("api")]
    [ApiController]
    [Authorize]
    public class CollectionController : ControllerBase
    {
        private readonly IAnimalCollectionService collectionService;

        public CollectionController(IAnimalCollectionService collectionService)
        {
            this.collectionService = collectionService;
        }

        [HttpGet("collection")]
        public async Task<ActionResult<CollectionProgress>> GetCollection(CancellationToken cancellationToken) =>
            Ok(await collectionService.GetCollectionAsync(User.RequiredId(), cancellationToken));

        /// <summary>
        /// What one of the user's recognitions did for their collection, which
        /// the dashboard tells them once it is made, and again once they say
        /// whether the model was right.
        /// </summary>
        [HttpGet("recognitions/{recognitionId:int}/find")]
        public async Task<ActionResult<CollectionFind>> GetFind(int recognitionId, CancellationToken cancellationToken) =>
            Ok(await collectionService.GetFindAsync(User.RequiredId(), recognitionId, cancellationToken));
    }
}
