namespace AnimalClassifier.Core.Recognitions.Feedback.Models
{
    using AnimalClassifier.Core.Data.Entities;
    using System.Text.Json.Serialization;

    /// <summary>
    /// The feedback a user gave on one of their recognitions, as they gave it
    /// and where its review stands.
    /// </summary>
    public class FeedbackDetails
    {
        [JsonConverter(typeof(JsonStringEnumConverter<FeedbackVerdict>))]
        public required FeedbackVerdict Verdict { get; init; }

        /// <summary>
        /// The animal the image shows; null when the model was right.
        /// </summary>
        public string? ActualAnimal { get; init; }

        public string? Comment { get; init; }

        public required bool AllowsTraining { get; init; }

        /// <summary>
        /// Only feedback that allows training is reviewed, so for any other
        /// this stays <see cref="FeedbackReviewStatus.Pending"/>.
        /// </summary>
        [JsonConverter(typeof(JsonStringEnumConverter<FeedbackReviewStatus>))]
        public required FeedbackReviewStatus ReviewStatus { get; init; }

        /// <summary>
        /// When it was given, or last changed.
        /// </summary>
        public required DateTime DateSubmitted { get; init; }

        public static FeedbackDetails From(RecognitionFeedback feedback) => new()
        {
            Verdict = feedback.Verdict,
            ActualAnimal = feedback.ActualAnimal,
            Comment = feedback.Comment,
            AllowsTraining = feedback.AllowsTraining,
            ReviewStatus = feedback.ReviewStatus,
            DateSubmitted = feedback.DateSubmitted
        };
    }
}
