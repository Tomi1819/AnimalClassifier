namespace AnimalClassifier.Core.Recognitions.History.Models
{
    using AnimalClassifier.Core.Recognitions.Feedback.Models;
    using AnimalClassifier.Core.Recognitions.Media;

    /// <summary>
    /// One entry in a user's own recognition history.
    /// </summary>
    public class RecognitionHistoryItem
    {
        public required int Id { get; init; }

        /// <summary>
        /// A link the uploaded image or video is loaded by, which runs out
        /// after an hour; see <see cref="IMediaLinkService"/>.
        /// </summary>
        public required string MediaPath { get; init; }

        public required string RecognizedAnimal { get; init; }

        public required DateTime DateRecognized { get; init; }

        public required float PredictionScore { get; init; }

        /// <summary>
        /// The number of frames examined; null for an image.
        /// </summary>
        public int? FramesProcessed { get; init; }

        public required bool IsVideo { get; init; }

        /// <summary>
        /// What its user said of it; null when they said nothing, which a
        /// video's always is.
        /// </summary>
        public FeedbackDetails? Feedback { get; init; }
    }
}
