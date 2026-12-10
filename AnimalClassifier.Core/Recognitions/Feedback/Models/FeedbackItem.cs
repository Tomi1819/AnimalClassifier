namespace AnimalClassifier.Core.Recognitions.Feedback.Models
{
    using AnimalClassifier.Core.Recognitions.Media;

    /// <summary>
    /// One of a user's recognitions they gave feedback on, and what they said.
    /// </summary>
    public class FeedbackItem
    {
        public required int RecognitionId { get; init; }

        /// <summary>
        /// A link the image is loaded by, which runs out after an hour; see
        /// <see cref="IMediaLinkService"/>.
        /// </summary>
        public required string ImagePath { get; init; }

        public required string RecognizedAnimal { get; init; }

        public required float PredictionScore { get; init; }

        public required DateTime DateRecognized { get; init; }

        public required FeedbackDetails Feedback { get; init; }
    }
}
