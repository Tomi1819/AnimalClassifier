namespace AnimalClassifier.Core.Recognitions.Achievements.Models
{
    /// <summary>
    /// One of the badges there are, and how far the user is towards it; see
    /// <see cref="Badges"/>.
    /// </summary>
    public class BadgeProgress
    {
        /// <summary>
        /// What the frontend knows it by, such as <c>"first-find"</c>.
        /// </summary>
        public required string Id { get; init; }

        /// <summary>
        /// Written to be shown as it stands.
        /// </summary>
        public required string Name { get; init; }

        /// <summary>
        /// What earns it, written to be shown as it stands.
        /// </summary>
        public required string Description { get; init; }

        /// <summary>
        /// How many times it is to be done.
        /// </summary>
        public required int Goal { get; init; }

        /// <summary>
        /// How many times it has been done, up to the goal.
        /// </summary>
        public required int Progress { get; init; }

        public required bool IsEarned { get; init; }

        /// <summary>
        /// When the goal was reached; null while it has not been.
        /// </summary>
        public DateTime? DateEarned { get; init; }
    }
}
