namespace AnimalClassifier.Core.Recognitions.Uploads.Models
{
    /// <summary>
    /// One animal seen in a video.
    /// </summary>
    public class AnimalSummary
    {
        public required string AnimalName { get; init; }

        /// <summary>
        /// The model's average confidence in it over the frames it was seen
        /// in, from 0 to 1.
        /// </summary>
        public required float AverageScore { get; init; }
    }
}
