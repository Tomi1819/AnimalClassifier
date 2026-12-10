namespace AnimalClassifier.Core.Recognitions.Uploads.Models
{
    using AnimalClassifier.Core.Recognitions.Media;

    /// <summary>
    /// The recognition an uploaded image was given.
    /// </summary>
    public class ImageUploadResult
    {
        /// <summary>
        /// The recognition's id, which <c>GET api/upload/{id}</c> reads it back by.
        /// </summary>
        public required int ImageId { get; init; }

        /// <summary>
        /// A link the image is loaded by, which runs out after an hour; see
        /// <see cref="IMediaLinkService"/>.
        /// </summary>
        public required string ImagePath { get; init; }

        public required string RecognizedAnimal { get; init; }

        public required DateTime DateRecognized { get; init; }

        public required float PredictionScore { get; init; }
    }
}
