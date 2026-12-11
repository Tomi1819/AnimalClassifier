namespace AnimalClassifier.Core.Recognitions.Training.Models
{
    /// <summary>
    /// An animal the model does not know, and how often users named it.
    /// </summary>
    public class RequestedAnimal
    {
        public required string AnimalName { get; init; }

        public required int Count { get; init; }
    }
}
