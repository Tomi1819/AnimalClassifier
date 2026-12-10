namespace AnimalClassifier.Core.Recognitions.Classification.Models
{
    /// <summary>
    /// The animal the model sees in an image, and how sure it is of it.
    /// </summary>
    public class Prediction
    {
        public required string Animal { get; init; }

        /// <summary>
        /// From 0 to 1.
        /// </summary>
        public required float Score { get; init; }
    }
}
