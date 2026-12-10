namespace AnimalClassifier.Core.Recognitions.Achievements
{
    using AnimalClassifier.Core.Data.Queries;
    using AnimalClassifier.Core.Recognitions.Classification;

    /// <summary>
    /// One user's recognitions, as the rules of their achievements read them:
    /// with the animals the model knows, and the time zone their days start
    /// and end in.
    /// </summary>
    public sealed class AchievementFacts
    {
        /// <param name="recognitions">In any order.</param>
        public AchievementFacts(IReadOnlyList<RecognitionFacts> recognitions, KnownAnimals knownAnimals, TimeZoneInfo timeZone)
        {
            // Put in order here, rather than trusted to come in it, as the
            // rules of the levels and the days in a row depend on it.
            Recognitions = recognitions.OrderBy(r => r.DateRecognized).ThenBy(r => r.Id).ToList();
            KnownAnimals = knownAnimals;
            TimeZone = timeZone;
        }

        /// <summary>
        /// Every one of the user's recognitions, cleared ones and videos
        /// included, in the order they were made: by when, and then by the
        /// order they were recorded in, as the collection orders them.
        /// </summary>
        public IReadOnlyList<RecognitionFacts> Recognitions { get; }

        /// <summary>
        /// The animals the model knows, which are the animals there are to
        /// find.
        /// </summary>
        public KnownAnimals KnownAnimals { get; }

        public TimeZoneInfo TimeZone { get; }

        /// <summary>
        /// The recognitions that find an animal the model knows. A video in
        /// which no animal showed clearly finds none, nor does one of an
        /// animal an older model knew and this one does not.
        /// </summary>
        public IEnumerable<RecognitionFacts> Finds => Recognitions.Where(r => KnownAnimals.Find(r.FoundAnimal) is not null);

        public bool Contains(int recognitionId) => Recognitions.Any(r => r.Id == recognitionId);
    }
}
