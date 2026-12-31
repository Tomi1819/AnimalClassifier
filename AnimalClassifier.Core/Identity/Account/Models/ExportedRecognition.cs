namespace AnimalClassifier.Core.Identity.Account.Models
{
    /// <summary>
    /// One recognition in its owner's copy of their data.
    /// </summary>
    public class ExportedRecognition
    {
        public required string RecognizedAnimal { get; init; }

        public required float PredictionScore { get; init; }

        /// <summary>
        /// The number of frames examined; null for an image.
        /// </summary>
        public int? FramesProcessed { get; init; }

        public required DateTime DateRecognized { get; init; }

        /// <summary>
        /// Whether the owner cleared it from their history. It is still kept,
        /// and counted by the statistics, so the copy includes it.
        /// </summary>
        public required bool IsCleared { get; init; }

        /// <summary>
        /// The uploaded image or video, as a path inside the archive.
        /// </summary>
        public required string File { get; init; }

        /// <summary>
        /// What the owner said of it; null when they said nothing.
        /// </summary>
        public ExportedFeedback? Feedback { get; init; }

        /// <summary>
        /// Where the owner found the animal; null when that is not known.
        /// </summary>
        public ExportedPlace? Place { get; init; }

        /// <summary>
        /// What the owner wrote down about it; null when they wrote nothing.
        /// </summary>
        public string? Note { get; init; }
    }
}
