namespace AnimalClassifier.Core.Recognitions.Collection.Models
{
    /// <summary>
    /// How far one user is with the collection: every animal the model knows,
    /// and which of them they have found.
    /// </summary>
    public class CollectionProgress
    {
        /// <summary>
        /// How many animals the model knows, which is how many there are to
        /// find.
        /// </summary>
        public required int KnownCount { get; init; }

        /// <summary>
        /// How many of them the user has found at least once.
        /// </summary>
        public required int FoundCount { get; init; }

        /// <summary>
        /// Every animal the model knows, found or not, in alphabetical order.
        /// </summary>
        public required IReadOnlyList<CollectedAnimal> Animals { get; init; }
    }
}
