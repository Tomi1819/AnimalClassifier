namespace AnimalClassifier.Core.Data.Entities
{
    /// <summary>
    /// What a user said of one of their recognitions: whether the model named
    /// the right animal, and which it was when it did not. A recognition has
    /// at most one, which its owner can change or withdraw, and which goes
    /// when the recognition does.
    /// </summary>
    public class RecognitionFeedback
    {
        /// <summary>
        /// The longest <see cref="ActualAnimal"/> kept.
        /// </summary>
        public const int MaxActualAnimalLength = 50;

        /// <summary>
        /// The longest <see cref="Comment"/> kept.
        /// </summary>
        public const int MaxCommentLength = 500;

        public RecognitionFeedback(int recognitionId, FeedbackVerdict verdict, string? actualAnimal, string? comment, bool allowsTraining, DateTime dateSubmitted)
        {
            RecognitionId = recognitionId;
            Change(verdict, actualAnimal, comment, allowsTraining, dateSubmitted);
        }

        // For EF Core, which sets each property from the database itself.
        private RecognitionFeedback()
        {
        }

        public int Id { get; private set; }

        public int RecognitionId { get; private set; }
        public Recognition Recognition { get; private set; } = null!;

        public FeedbackVerdict Verdict { get; private set; }

        /// <summary>
        /// The animal the image shows, when the model named another: one the
        /// model knows for <see cref="FeedbackVerdict.WrongAnimal"/>, and the
        /// user's own word for <see cref="FeedbackVerdict.UnlistedAnimal"/>.
        /// Null when the model was right.
        /// </summary>
        public string? ActualAnimal { get; private set; }

        public string? Comment { get; private set; }

        /// <summary>
        /// Whether the user agreed to the image being used to train the model.
        /// Without it, the feedback only counts towards what administrators
        /// are told of the model's mistakes, and nobody reviews it.
        /// </summary>
        public bool AllowsTraining { get; private set; }

        public FeedbackReviewStatus ReviewStatus { get; private set; }

        /// <summary>
        /// When it was given, or last changed.
        /// </summary>
        public DateTime DateSubmitted { get; private set; }

        /// <summary>
        /// When it was last accepted or rejected; null while it waits.
        /// </summary>
        public DateTime? DateReviewed { get; private set; }

        /// <summary>
        /// What the user says of the recognition now. A review was of what the
        /// feedback said then, so a changed one waits for another.
        /// </summary>
        public void Change(FeedbackVerdict verdict, string? actualAnimal, string? comment, bool allowsTraining, DateTime dateSubmitted)
        {
            Verdict = verdict;
            ActualAnimal = actualAnimal;
            Comment = comment;
            AllowsTraining = allowsTraining;
            DateSubmitted = dateSubmitted;
            ReviewStatus = FeedbackReviewStatus.Pending;
            DateReviewed = null;
        }

        /// <summary>
        /// Accepts or rejects it, to train the model on or not.
        /// </summary>
        /// <exception cref="ArgumentOutOfRangeException">
        /// When the status is <see cref="FeedbackReviewStatus.Pending"/>, which
        /// is no review's outcome.
        /// </exception>
        public void Review(FeedbackReviewStatus status, DateTime dateReviewed)
        {
            if (status == FeedbackReviewStatus.Pending)
            {
                throw new ArgumentOutOfRangeException(nameof(status), status, "A review accepts or rejects.");
            }

            ReviewStatus = status;
            DateReviewed = dateReviewed;
        }
    }
}
