namespace AnimalClassifier.Core.Recognitions.Training.Models
{
    using AnimalClassifier.Core.Data.Entities;
    using AnimalClassifier.Core.Recognitions.Media;
    using System.Text.Json.Serialization;

    /// <summary>
    /// One feedback offered for training, as an administrator reviews it. It
    /// leaves out whose it is, which deciding whether its image shows the
    /// animal it says does not need.
    /// </summary>
    public class FeedbackReviewItem
    {
        public required int Id { get; init; }

        /// <summary>
        /// A link the image is loaded by, which runs out after an hour; see
        /// <see cref="IMediaLinkService"/>.
        /// </summary>
        public required string ImagePath { get; init; }

        public required string RecognizedAnimal { get; init; }

        public required float PredictionScore { get; init; }

        [JsonConverter(typeof(JsonStringEnumConverter<FeedbackVerdict>))]
        public required FeedbackVerdict Verdict { get; init; }

        /// <summary>
        /// The animal the image would be trained as.
        /// </summary>
        public required string Label { get; init; }

        /// <summary>
        /// Whether the model knows <see cref="Label"/> already. One it does
        /// not would be a new animal for it to learn.
        /// </summary>
        public required bool IsKnownAnimal { get; init; }

        public string? Comment { get; init; }

        [JsonConverter(typeof(JsonStringEnumConverter<FeedbackReviewStatus>))]
        public required FeedbackReviewStatus ReviewStatus { get; init; }

        public required DateTime DateSubmitted { get; init; }

        public DateTime? DateReviewed { get; init; }
    }
}
