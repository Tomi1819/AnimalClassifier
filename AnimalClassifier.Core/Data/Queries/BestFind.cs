namespace AnimalClassifier.Core.Data.Queries
{
    using AnimalClassifier.Core.Data.Entities;

    /// <summary>
    /// The recognition that shows an animal best.
    /// </summary>
    public sealed record BestFind
    {
        /// <summary>
        /// The animal it finds, which is not the one the model named when
        /// the user named another.
        /// </summary>
        public required string AnimalName { get; init; }

        /// <summary>
        /// With its feedback.
        /// </summary>
        public required Recognition Recognition { get; init; }
    }
}
