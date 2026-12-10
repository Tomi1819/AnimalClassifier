namespace AnimalClassifier.Core.Recognitions.Training.Models
{
    /// <summary>
    /// An animal the model named in place of another it knows, and how often
    /// users said so.
    /// </summary>
    public class CommonMistake
    {
        public required string RecognizedAnimal { get; init; }

        public required string ActualAnimal { get; init; }

        public required int Count { get; init; }
    }
}
