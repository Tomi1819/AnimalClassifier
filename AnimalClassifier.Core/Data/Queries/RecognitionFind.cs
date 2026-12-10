namespace AnimalClassifier.Core.Data.Queries
{
    /// <summary>
    /// What one recognition found for its user's collection.
    /// </summary>
    public sealed record RecognitionFind
    {
        /// <summary>
        /// The animal the model named.
        /// </summary>
        public string RecognizedAnimal { get; init; } = string.Empty;

        /// <summary>
        /// The animal it finds, by the rule <see cref="RecognitionFacts.Projection"/>
        /// sets out; null when it finds none.
        /// </summary>
        public string? FoundAnimal { get; init; }

        /// <summary>
        /// Whether the user said anything of it.
        /// </summary>
        public bool HasFeedback { get; init; }

        /// <summary>
        /// Whether it is the first of the user's recognitions to find its
        /// animal, by when each was made and then by the order they were
        /// recorded in.
        /// </summary>
        public bool IsFirstFind { get; init; }
    }
}
