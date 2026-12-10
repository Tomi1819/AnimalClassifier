namespace AnimalClassifier.Core.Data.Queries
{
    /// <summary>
    /// The file of the recognition that shows an animal best.
    /// </summary>
    public sealed record BestFind
    {
        public string AnimalName { get; init; } = string.Empty;

        public string FileName { get; init; } = string.Empty;
    }
}
