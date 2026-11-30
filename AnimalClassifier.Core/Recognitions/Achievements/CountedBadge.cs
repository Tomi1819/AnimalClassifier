namespace AnimalClassifier.Core.Recognitions.Achievements
{
    /// <summary>
    /// A badge earned on the day something has happened as many times as its
    /// goal, whatever happened in between.
    /// </summary>
    public sealed class CountedBadge : Badge
    {
        private readonly Func<AchievementFacts, IEnumerable<Occasion>> occasions;

        /// <param name="occasions">Each of the times it happened, in any order.</param>
        public CountedBadge(string id, string name, string description, int goal, Func<AchievementFacts, IEnumerable<Occasion>> occasions)
            : base(id, name, description, goal)
        {
            ArgumentNullException.ThrowIfNull(occasions);

            this.occasions = occasions;
        }

        // Those at the same moment are put in the order of their recognitions,
        // so that the same one always reaches the goal.
        public override (int Progress, Occasion? Earned) Measure(AchievementFacts facts)
        {
            var first = occasions(facts)
                .OrderBy(occasion => occasion.Date)
                .ThenBy(occasion => occasion.RecognitionId)
                .Take(Goal)
                .ToList();

            return (first.Count, first.Count == Goal ? first[^1] : null);
        }
    }
}
