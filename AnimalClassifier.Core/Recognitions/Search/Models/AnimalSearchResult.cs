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
        /// How often it was recognised next to the match recognised most: 1
        /// for that one, and less for the rest.
        /// </summary>
        public required float Accuracy { get; init; }

        /// <summary>
        /// A link to each of the most recent images, as many as
        /// <see cref="AnimalSearchService.MaxImagesPerAnimal"/>, most recent
        /// first. Each runs out after an hour; see <see cref="IMediaLinkService"/>.
        /// </summary>
        public required IReadOnlyList<string> ImagePaths { get; init; }
    }
}
