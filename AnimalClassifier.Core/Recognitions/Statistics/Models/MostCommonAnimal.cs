namespace AnimalClassifier.Core.Recognitions.Statistics.Models
{
    /// <summary>
    /// One of the animals recognised most, and how many times it was.
    /// </summary>
    public class MostCommonAnimal
    {
        public required string AnimalName { get; init; }

        public required int Count { get; init; }

        /// <summary>
        /// Whether a search for the animal finds any image of it. One seen only
        /// in videos, or only in recognitions since cleared, has none.
        /// </summary>
        public required bool HasImages { get; init; }
    }
}
