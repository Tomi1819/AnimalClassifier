namespace AnimalClassifier.Core.Data.Queries
{
    /// <summary>
    /// An animal a user found, with how many of their recognitions found it,
    /// and when the first did.
    /// </summary>
    public sealed record AnimalFinds
    {
        public string AnimalName { get; init; } = string.Empty;

        public int Count { get; init; }

        public DateTime FirstFound { get; init; }
    }
}
