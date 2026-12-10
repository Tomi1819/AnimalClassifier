namespace AnimalClassifier.Core.Recognitions.Uploads.Models
{
    using AnimalClassifier.Core.Recognitions.Media;

    /// <summary>
    /// What an uploaded video was found to show.
    /// </summary>
    public class VideoUploadResult
    {
        /// <summary>
        /// The recognition's id, as the history lists it.
        /// </summary>
        public required int VideoId { get; init; }

        /// <summary>
        /// How many of its frames were classified.
        /// </summary>
        public required int FramesProcessed { get; init; }

        /// <summary>
        /// The animals seen clearly enough to count, strongest first. None for
        /// a video in which no animal was.
        /// </summary>
        public required IReadOnlyList<AnimalSummary> TopAnimals { get; init; }

        /// <summary>
        /// A link the video is loaded by, which runs out after an hour; see
        /// <see cref="IMediaLinkService"/>.
        /// </summary>
        public required string VideoPath { get; init; }
    }
}
