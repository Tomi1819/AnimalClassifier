namespace AnimalClassifier.Core.Recognitions.Achievements.Models
{
    /// <summary>
    /// One of the levels there are, and whether the user has reached it; see
    /// <see cref="Levels"/>.
    /// </summary>
    public class AchievementLevel
    {
        /// <summary>
        /// Its place among the levels, counted from 1.
        /// </summary>
        public required int Number { get; init; }

        /// <summary>
        /// Written to be shown as it stands.
        /// </summary>
        public required string Name { get; init; }

        /// <summary>
        /// How many animals are to be found to reach it.
        /// </summary>
        public required int AnimalsNeeded { get; init; }

        public required bool IsReached { get; init; }
    }
}
