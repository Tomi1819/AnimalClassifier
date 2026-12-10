namespace AnimalClassifier.Core.Recognitions.Achievements
{
    using AnimalClassifier.Core.Data.Entities;
    using AnimalClassifier.Core.Data.Queries;

    /// <summary>
    /// Every badge there is to earn, in the order they are shown. A badge is
    /// added by adding it here; the frontend shows any it has no picture for
    /// with a plain one.
    /// </summary>
    public static class Badges
    {
        public const string FirstFind = "first-find";
        public const string SharpEye = "sharp-eye";
        public const string FilmMaker = "film-maker";
        public const string Teacher = "teacher";
        public const string Corrector = "corrector";
        public const string Discoverer = "discoverer";
        public const string HelpingHand = "helping-hand";
        public const string OnARoll = "on-a-roll";

        /// <summary>
        /// The least score at which the model's right answer earns
        /// <see cref="SharpEye"/>.
        /// </summary>
        public const float SharpEyeScore = SharpEyePercent / 100f;

        // Each is also told to the user in its badge's description.
        private const int SharpEyePercent = 95;
        private const int TeacherGoal = 10;
        private const int CorrectorGoal = 5;
        private const int OnARollGoal = 7;

        public static IReadOnlyList<Badge> All { get; } =
        [
            new CountedBadge(FirstFind, "First find", "Find your first animal.", 1,
                facts => facts.Finds.Select(WhenMade)),

            // Right in what it named, as the collection takes it: the user
            // said so, or did not say otherwise.
            new CountedBadge(SharpEye, "Sharp eye", $"Get a right answer the model was at least {SharpEyePercent}% sure of.", 1,
                facts => facts.Finds
                    .Where(r => r.PredictionScore >= SharpEyeScore
                        && facts.KnownAnimals.Find(r.FoundAnimal) == facts.KnownAnimals.Find(r.RecognizedAnimal))
                    .Select(WhenMade)),

            new CountedBadge(FilmMaker, "Film-maker", "Find an animal in a video.", 1,
                facts => facts.Finds.Where(r => MediaFile.IsVideo(r.FileName)).Select(WhenMade)),

            new CountedBadge(Teacher, "Teacher", $"Tell us whether the model was right {TeacherGoal} times.", TeacherGoal,
                facts => WhenFeedbackGiven(facts, verdict: null)),

            new CountedBadge(Corrector, "Corrector", $"Name the right animal {CorrectorGoal} times when the model was wrong.", CorrectorGoal,
                facts => WhenFeedbackGiven(facts, FeedbackVerdict.WrongAnimal)),

            new CountedBadge(Discoverer, "Discoverer", "Show the model an animal it does not know yet.", 1,
                facts => WhenFeedbackGiven(facts, FeedbackVerdict.UnlistedAnimal)),

            new CountedBadge(HelpingHand, "Helping hand", "Share an image to train the model on, and have it accepted.", 1,
                facts => facts.Recognitions
                    .Where(r => r.DateAcceptedForTraining is not null)
                    .Select(r => new Occasion(r.DateAcceptedForTraining!.Value, r.Id))),

            // Whatever was found, so that an unclear photo does not break a run.
            new StreakBadge(OnARoll, "On a roll", $"Upload an image or video {OnARollGoal} days in a row. Your best run counts.", OnARollGoal)
        ];

        private static Occasion WhenMade(RecognitionFacts recognition) => new(recognition.DateRecognized, recognition.Id);

        // Feedback with the verdict, or with any when it is null, dated when it
        // was last given, since changing it is giving it again.
        private static IEnumerable<Occasion> WhenFeedbackGiven(AchievementFacts facts, FeedbackVerdict? verdict) =>
            facts.Recognitions
                .Where(r => r.Verdict is not null && (verdict is null || r.Verdict == verdict))
                .Select(r => new Occasion(r.DateFeedbackSubmitted!.Value, r.Id));
    }
}
