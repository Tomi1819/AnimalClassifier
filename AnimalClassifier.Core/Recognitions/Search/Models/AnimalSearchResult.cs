namespace AnimalClassifier.Core.Recognitions.Search.Models
{
    using AnimalClassifier.Core.Recognitions.Media;

    /// <summary>
    /// One animal that matched a search, and the images it was recognised in.
    /// </summary>
    public class AnimalSearchResult
    {
        public required string AnimalName { get; init; }

        /// <summary>
        /// How many of the user's images it was recognised in.
        /// </summary>
        public required int Count { get; init; }

        /// <summary>
        /// The recognitions of the most recent images, as many as
        /// <see cref="AnimalSearchService.MaxImagesPerAnimal"/>, most recent
        /// first, each as every answer shows one, so that the page can open
        /// it. Each link runs out after an hour; see <see cref="IMediaLinkService"/>.
        /// </summary>
        public required IReadOnlyList<RecognitionDetails> Images { get; init; }
    }
}
