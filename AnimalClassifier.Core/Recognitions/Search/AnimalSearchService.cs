namespace AnimalClassifier.Core.Recognitions.Search
{
    using AnimalClassifier.Core.Common.Exceptions;
    using AnimalClassifier.Core.Data.Queries;
    using AnimalClassifier.Core.Recognitions.Media;
    using AnimalClassifier.Core.Recognitions.Search.Models;
    using static AnimalClassifier.Core.Recognitions.Search.SearchMessages;

    public class AnimalSearchService : IAnimalSearchService
    {
        /// <summary>
        /// How often, next to the match recognised most, an animal has to have
        /// been recognised to be shown. A term such as "a" matches nearly
        /// every animal, and this keeps the rare ones from crowding the page.
        /// The animal the term names in full is shown however rare it is.
        /// </summary>
        public const float MinRelativeCount = 0.7f;

        /// <summary>
        /// How many images are shown of each animal, the most recent ones. An
        /// animal can be recognised in any number, and each takes a link of its
        /// own to answer with.
        /// </summary>
        public const int MaxImagesPerAnimal = 12;

        private readonly IRecognitionSearchQueries recognitionSearch;
        private readonly IMediaLinkService mediaLinks;

        public AnimalSearchService(IRecognitionSearchQueries recognitionSearch, IMediaLinkService mediaLinks)
        {
            this.recognitionSearch = recognitionSearch;
            this.mediaLinks = mediaLinks;
        }

        public async Task<IReadOnlyList<AnimalSearchResult>> SearchAsync(string userId, string? searchTerm, CancellationToken cancellationToken)
        {
            if (string.IsNullOrWhiteSpace(searchTerm))
            {
                throw new RequestRefusedException(EnterSearchTerm);
            }

            var term = searchTerm.Trim();

            // Only images can be shown on the page; a video is left out.
            var matches = await recognitionSearch.CountByAnimalNameAsync(userId, term, MediaFile.ImageExtensions, cancellationToken);

            if (matches.Count == 0)
            {
                throw new NotFoundException(NoMatches);
            }

            var mostRecognised = matches.Max(match => match.Count);

            // A name can be part of another, as cat is of caterpillar, so the
            // animal asked for by its own is always shown, and first.
            var shown = matches
                .Where(match => IsNamed(match, term) || RelativeCount(match, mostRecognised) >= MinRelativeCount)
                .OrderByDescending(match => IsNamed(match, term))
                .ToList();

            var latest = await recognitionSearch.GetLatestByAnimalsAsync(
                userId, shown.Select(match => match.AnimalName), MediaFile.ImageExtensions, MaxImagesPerAnimal, cancellationToken);

            // Matched to the animals the way the database grouped them, whose
            // collation ignores case.
            var imagesByAnimal = latest.ToLookup(recognition => recognition.AnimalName, StringComparer.OrdinalIgnoreCase);

            return shown
                .Select(match => new AnimalSearchResult
                {
                    AnimalName = match.AnimalName,
                    Count = match.Count,
                    ImagePaths = imagesByAnimal[match.AnimalName]
                        .Select(recognition => mediaLinks.CreateLink(recognition.UserId, recognition.FileName))
                        .ToList()
                })
                .ToList();
        }

        private static bool IsNamed(AnimalCount match, string term) =>
            string.Equals(match.AnimalName, term, StringComparison.OrdinalIgnoreCase);

        /// <summary>
        /// How often an animal was recognised next to the match recognised
        /// most: 1 for that one, and less for the rest.
        /// </summary>
        private static float RelativeCount(AnimalCount match, int mostRecognised) =>
            (float)match.Count / mostRecognised;
    }
}
