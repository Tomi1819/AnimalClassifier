namespace AnimalClassifier.Core.Identity.Account.Models
{
    using AnimalClassifier.Core.Data.Entities;
    using System.Text.Json.Serialization;

    /// <summary>
    /// What the owner said of one of their recognitions, in their copy of
    /// their data.
    /// </summary>
    public class ExportedFeedback
    {
        [JsonConverter(typeof(JsonStringEnumConverter<FeedbackVerdict>))]
        public required FeedbackVerdict Verdict { get; init; }

        /// <summary>
        /// The animal the image shows; null when the model was right.
        /// </summary>
        public string? ActualAnimal { get; init; }

        public string? Comment { get; init; }

        public required bool AllowsTraining { get; init; }

        [JsonConverter(typeof(JsonStringEnumConverter<FeedbackReviewStatus>))]
        public required FeedbackReviewStatus ReviewStatus { get; init; }

        public required DateTime DateSubmitted { get; init; }
    }
}
