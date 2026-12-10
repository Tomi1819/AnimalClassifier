namespace AnimalClassifier.Core.Recognitions.Achievements.Models
{
    /// <summary>
    /// What one recognition earned its user: what it was the one to reach,
    /// rather than all it counted towards.
    /// </summary>
    public class RecognitionAchievements
    {
        /// <summary>
        /// The level it took them up to; null when it took them up none.
        /// </summary>
        public AchievementLevel? NewLevel { get; init; }

        /// <summary>
        /// The badges it earned them, in the order they are shown; none when
        /// it earned none.
        /// </summary>
        public required IReadOnlyList<BadgeProgress> NewBadges { get; init; }
    }
}
