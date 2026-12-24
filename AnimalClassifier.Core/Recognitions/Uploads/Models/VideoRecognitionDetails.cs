namespace AnimalClassifier.Core.Recognitions.Uploads.Models
{
    /// <summary>
    /// An uploaded video's recognition, and the animals seen in it, which
    /// only its upload can tell, as they are not kept.
    /// </summary>
    public record VideoRecognitionDetails : RecognitionDetails
    {
        /// <summary>
        /// The animals seen clearly enough to count, strongest first. None for
        /// a video in which no animal was.
        /// </summary>
        public required IReadOnlyList<AnimalSummary> TopAnimals { get; init; }
    }
}
