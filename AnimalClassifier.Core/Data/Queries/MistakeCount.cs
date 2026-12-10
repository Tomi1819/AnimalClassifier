namespace AnimalClassifier.Core.Data.Queries
{
    /// <summary>
    /// An animal the model named in place of another it knows, and how often
    /// users said so.
    /// </summary>
    public sealed record MistakeCount
    {
        /// <summary>
        /// The animal the model named.
        /// </summary>
        public string RecognizedAnimal { get; init; } = string.Empty;

        /// <summary>
        /// The animal the users said the image shows instead.
        /// </summary>
        public string ActualAnimal { get; init; } = string.Empty;

        public int Count { get; init; }
    }
}
