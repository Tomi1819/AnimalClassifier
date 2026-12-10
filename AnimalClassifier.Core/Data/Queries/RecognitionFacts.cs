namespace AnimalClassifier.Core.Data.Queries
{
    using AnimalClassifier.Core.Data.Entities;
    using System.Linq.Expressions;

    /// <summary>
    /// One recognition as the collection and the achievements read it: what
    /// the model saw, the animal it finds, and what the user said of it.
    /// </summary>
    public sealed record RecognitionFacts
    {
        public int Id { get; init; }

        /// <summary>
        /// The name of the image or video it was made from, whose extension
        /// tells the two apart.
        /// </summary>
        public string FileName { get; init; } = string.Empty;

        public DateTime DateRecognized { get; init; }

        /// <summary>
        /// The animal the model named, as the recognition records it.
        /// </summary>
        public string RecognizedAnimal { get; init; } = string.Empty;

        public float PredictionScore { get; init; }

        /// <summary>
        /// The animal it finds, by the rule <see cref="Projection"/> sets out;
        /// null when it finds none.
        /// </summary>
        public string? FoundAnimal { get; init; }

        /// <summary>
        /// What the user said of it; null when they said nothing.
        /// </summary>
        public FeedbackVerdict? Verdict { get; init; }

        /// <summary>
        /// When they said it, or last changed it; null when they said nothing.
        /// </summary>
        public DateTime? DateFeedbackSubmitted { get; init; }

        /// <summary>
        /// When an administrator accepted its image to train the model on;
        /// null unless the user allowed that and it was accepted.
        /// </summary>
        public DateTime? DateAcceptedForTraining { get; init; }

        /// <summary>
        /// Reads each recognition's facts in a form the database can run, so
        /// that every query that counts what a user has found counts by this
        /// one rule.
        ///
        /// A recognition finds the animal its user says it shows: the one the
        /// model named when they said it was right, or the other they named in
        /// its place. One they said nothing of finds the animal the model named
        /// when the model was at least the minimum score sure of it, and none
        /// when it was less. One they said shows an animal the model does not
        /// know finds none. Whether case matters in a name is the database's
        /// collation's to say, and SQL Server's default ignores it.
        /// </summary>
        public static Expression<Func<AnimalRecognitionLog, RecognitionFacts>> Projection(float minimumScore) =>
            l => new RecognitionFacts
            {
                Id = l.Id,
                FileName = l.FileName,
                DateRecognized = l.DateRecognized,
                RecognizedAnimal = l.AnimalName,
                PredictionScore = l.PredictionScore,
                FoundAnimal = l.Feedback == null
                    ? (l.PredictionScore >= minimumScore ? l.AnimalName : null)
                    : l.Feedback.Verdict == FeedbackVerdict.Correct ? l.AnimalName
                    : l.Feedback.Verdict == FeedbackVerdict.WrongAnimal ? l.Feedback.ActualAnimal
                    : null,
                Verdict = l.Feedback != null ? l.Feedback.Verdict : null,
                DateFeedbackSubmitted = l.Feedback != null ? l.Feedback.DateSubmitted : null,
                DateAcceptedForTraining = l.Feedback != null
                    && l.Feedback.AllowsTraining
                    && l.Feedback.ReviewStatus == FeedbackReviewStatus.Accepted
                        ? l.Feedback.DateReviewed
                        : null
            };
    }
}
