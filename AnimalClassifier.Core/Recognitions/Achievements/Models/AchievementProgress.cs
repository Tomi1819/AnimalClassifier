namespace AnimalClassifier.Core.Recognitions.Achievements.Models
{
    /// <summary>
    /// Everything one user has achieved: the level they are at, and the badges
    /// they have earned and are working towards.
    /// </summary>
    public class AchievementProgress
    {
        /// <summary>
        /// How many of the animals the model knows the user has found, which
        /// is what the levels count.
        /// </summary>
        public required int FoundCount { get; init; }

        /// <summary>
        /// How many animals the model knows, which is what the last level
        /// needs.
        /// </summary>
        public required int KnownCount { get; init; }

        /// <summary>
        /// The highest level the user has reached.
        /// </summary>
        public required AchievementLevel Level { get; init; }

        /// <summary>
        /// The one after it; null at the last.
        /// </summary>
        public AchievementLevel? NextLevel { get; init; }

        /// <summary>
        /// Every level there is, from the first.
        /// </summary>
        public required IReadOnlyList<AchievementLevel> Levels { get; init; }

        /// <summary>
        /// Every badge there is, earned or not, in the order they are shown.
        /// </summary>
        public required IReadOnlyList<BadgeProgress> Badges { get; init; }
    }
}
