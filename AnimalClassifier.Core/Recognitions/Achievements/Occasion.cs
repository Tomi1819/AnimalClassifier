namespace AnimalClassifier.Core.Recognitions.Achievements
{
    /// <summary>
    /// One of the times something that counts towards a badge happened: when,
    /// and which recognition it happened with.
    /// </summary>
    public sealed record Occasion(DateTime Date, int RecognitionId);
}
