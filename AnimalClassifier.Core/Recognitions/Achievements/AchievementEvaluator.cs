namespace AnimalClassifier.Core.Recognitions.Achievements
{
    using AnimalClassifier.Core.Data.Queries;
    using AnimalClassifier.Core.Recognitions.Achievements.Models;

    /// <summary>
    /// Works out a user's achievements from their recognitions, by the rules
    /// <see cref="Levels"/> and <see cref="Badges"/> set. It reads nothing
    /// itself, so the same facts always give the same achievements.
    /// </summary>
    public static class AchievementEvaluator
    {
        public static AchievementProgress Evaluate(AchievementFacts facts)
        {
            ArgumentNullException.ThrowIfNull(facts);

            var firstFinds = FirstFinds(facts);
            var levels = MeasureLevels(facts, firstFinds);

            return new AchievementProgress
            {
                FoundCount = firstFinds.Count,
                KnownCount = facts.KnownCount,
                Level = levels.Last(level => level.IsReached),
                NextLevel = levels.FirstOrDefault(level => !level.IsReached),
                Levels = levels,
                Badges = Badges.All.Select(badge => Measure(badge, facts).Progress).ToList()
            };
        }

        /// <summary>
        /// What one of the recognitions earned: the level it found the last
        /// animal for, and the badges whose goal it reached. No other
        /// recognition earned the same, though others counted towards it.
        /// </summary>
        public static RecognitionAchievements EvaluateRecognition(AchievementFacts facts, int recognitionId)
        {
            ArgumentNullException.ThrowIfNull(facts);

            var firstFinds = FirstFinds(facts);

            return new RecognitionAchievements
            {
                // The first level needs no animal, so no recognition reached it.
                NewLevel = MeasureLevels(facts, firstFinds)
                    .Skip(1)
                    .FirstOrDefault(level => level.IsReached && firstFinds[level.AnimalsNeeded - 1].Id == recognitionId),
                NewBadges = Badges.All
                    .Select(badge => Measure(badge, facts))
                    .Where(badge => badge.EarnedBy == recognitionId)
                    .Select(badge => badge.Progress)
                    .ToList()
            };
        }

        // The recognition that first found each animal, in the order they were
        // made.
        private static List<RecognitionFacts> FirstFinds(AchievementFacts facts) =>
            facts.Finds.DistinctBy(r => facts.KnownAnimal(r.FoundAnimal)).ToList();

        private static List<AchievementLevel> MeasureLevels(AchievementFacts facts, List<RecognitionFacts> firstFinds) =>
            Levels.For(facts.KnownCount)
                .Select((level, index) => new AchievementLevel
                {
                    Number = index + 1,
                    Name = level.Name,
                    AnimalsNeeded = level.AnimalsNeeded,
                    IsReached = firstFinds.Count >= level.AnimalsNeeded,
                    DateReached = level.AnimalsNeeded > 0 && firstFinds.Count >= level.AnimalsNeeded
                        ? firstFinds[level.AnimalsNeeded - 1].DateRecognized
                        : null
                })
                .ToList();

        private static (BadgeProgress Progress, int? EarnedBy) Measure(Badge badge, AchievementFacts facts)
        {
            var (progress, earned) = badge.Measure(facts);

            var badgeProgress = new BadgeProgress
            {
                Id = badge.Id,
                Name = badge.Name,
                Description = badge.Description,
                Goal = badge.Goal,
                Progress = progress,
                IsEarned = earned is not null,
                DateEarned = earned?.Date
            };

            return (badgeProgress, earned?.RecognitionId);
        }
    }
}
