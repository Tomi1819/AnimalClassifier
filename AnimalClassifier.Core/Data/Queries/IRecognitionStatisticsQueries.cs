namespace AnimalClassifier.Core.Data.Queries
{
    /// <summary>
    /// The statistics page's counts, read across one user's recognitions,
    /// cleared ones included.
    /// </summary>
    public interface IRecognitionStatisticsQueries
    {
        /// <summary>
        /// How many recognitions the user has made.
        /// </summary>
        Task<int> CountAsync(string userId, CancellationToken cancellationToken);

        /// <summary>
        /// The animals the user recognised most, with how often each was, most
        /// first. A video nothing was recognised in names no animal, and is
        /// left out.
        /// </summary>
        /// <param name="count">How many animals to read.</param>
        Task<IReadOnlyList<AnimalCount>> GetMostRecognisedAnimalsAsync(string userId, int count, CancellationToken cancellationToken);

        /// <summary>
        /// Which of the animals have a recognition in the user's history, so
        /// not a cleared one, of a file with one of the extensions.
        /// </summary>
        Task<IReadOnlyList<string>> GetAnimalsInHistoryAsync(string userId, IEnumerable<string> animalNames, IEnumerable<string> extensions, CancellationToken cancellationToken);

        /// <summary>
        /// When each recognition the user made since the date was made, and
        /// nothing else about them.
        /// </summary>
        Task<IReadOnlyList<DateTime>> GetDatesSinceAsync(string userId, DateTime since, CancellationToken cancellationToken);
    }
}
