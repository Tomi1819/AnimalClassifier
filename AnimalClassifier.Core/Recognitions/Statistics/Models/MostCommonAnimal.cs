namespace AnimalClassifier.Core.Recognitions.Statistics.Models
{
    /// <summary>
    /// One of the animals recognised most, and how many times it was.
    /// </summary>
    public class MostCommonAnimal
    {
        public required string AnimalName { get; init; }

        public required int Count { get; init; }
    }
}
