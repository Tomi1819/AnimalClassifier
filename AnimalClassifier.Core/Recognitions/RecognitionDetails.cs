namespace AnimalClassifier.Core.Recognitions
{
    using AnimalClassifier.Core.Data.Entities;
    using AnimalClassifier.Core.Recognitions.Media;

    /// <summary>
    /// One of a user's recognitions, as every answer about one shows it: an
    /// upload's, the history's, the feedback list's, and its own.
    /// </summary>
    public record RecognitionDetails
    {
        public required int Id { get; init; }

        /// <summary>
        /// A link the uploaded image or video is loaded by, which runs out
        /// after an hour; see <see cref="IMediaLinkService"/>.
        /// </summary>
        public required string MediaPath { get; init; }

        public required bool IsVideo { get; init; }

        /// <summary>
        /// The animal the model named. For a video, the one seen in it most
        /// clearly.
        /// </summary>
        public required string RecognizedAnimal { get; init; }

        /// <summary>
        /// How sure the model was of it, from 0 to 1. For a video, its
        /// average over the frames it was seen in.
        /// </summary>
        public required float PredictionScore { get; init; }

        /// <summary>
        /// The number of frames examined; null for an image.
        /// </summary>
        public int? FramesProcessed { get; init; }

        public required DateTime DateRecognized { get; init; }

        /// <summary>
        /// What its user said of it; null when they said nothing, which a
        /// video's always is.
        /// </summary>
        public FeedbackDetails? Feedback { get; init; }

        /// <summary>
        /// Where its user found the animal; null when that is not known. Meant
        /// for its user alone, so an answer to anyone else leaves it out.
        /// </summary>
        public PlaceDetails? Place { get; init; }

        /// <summary>
        /// What its user wrote down about it; null when they wrote nothing.
        /// Meant for its user alone, as <see cref="Place"/> is.
        /// </summary>
        public string? Note { get; init; }

        /// <param name="mediaPath">The link its file is loaded by.</param>
        public static RecognitionDetails From(Recognition recognition, string mediaPath) => new()
        {
            Id = recognition.Id,
            MediaPath = mediaPath,
            IsVideo = MediaFile.IsVideo(recognition.FileName),
            RecognizedAnimal = recognition.AnimalName,
            PredictionScore = recognition.PredictionScore,
            FramesProcessed = recognition.FramesProcessed,
            DateRecognized = recognition.DateRecognized,
            Feedback = recognition.Feedback is null ? null : FeedbackDetails.From(recognition.Feedback),
            Place = recognition.Place is null ? null : PlaceDetails.From(recognition.Place),
            Note = recognition.Note
        };
    }
}
