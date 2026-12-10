namespace AnimalClassifier.Core.Data.Queries
{
    /// <summary>
    /// What the collection is made of: the animals one user has found, by the
    /// rule <see cref="RecognitionFacts.Projection"/> sets out, and the image
    /// that shows each best.
    /// </summary>
    public interface IRecognitionCollectionQueries
    {
        /// <summary>
        /// Every animal the user found, with how many of their recognitions
        /// found it and when the first did, read across all of them, cleared
        /// ones and videos included.
        /// </summary>
        Task<IReadOnlyList<(string AnimalName, int Count, DateTime FirstFound)>> CountFindsByAnimalAsync(string userId, float minimumScore, CancellationToken cancellationToken);

        /// <summary>
        /// For each of the animals, the file of the user's recognition that
        /// shows it best, among those that found it in a file with one of the
        /// extensions, leaving out the cleared ones. One the user said shows
        /// the animal comes before one only the model was sure of; then the
        /// one the model was surest of, and of those equally sure, the most
        /// recent. An animal with no such recognition has none.
        /// </summary>
        Task<IReadOnlyList<(string AnimalName, string FileName)>> GetBestFindsAsync(string userId, IEnumerable<string> animalNames, IEnumerable<string> extensions, float minimumScore, CancellationToken cancellationToken);

        /// <summary>
        /// What one of the user's recognitions found: the animal the model
        /// named, the animal it found if any, whether the user said anything
        /// of it, and whether it is the first of their recognitions to find
        /// that animal, by when each was made and then by the order they were
        /// recorded in. Null when it does not exist or is another user's.
        /// </summary>
        Task<(string RecognizedAnimal, string? FoundAnimal, bool HasFeedback, bool IsFirstFind)?> GetFindAsync(string userId, int recognitionId, float minimumScore, CancellationToken cancellationToken);
    }
}
