namespace AnimalClassifier.Core.Data.Queries
{
    /// <summary>
    /// An animal, and how many of what was counted name it.
    /// </summary>
    public sealed record AnimalCount
    {
        public string AnimalName { get; init; } = string.Empty;

        public int Count { get; init; }
    }
}
