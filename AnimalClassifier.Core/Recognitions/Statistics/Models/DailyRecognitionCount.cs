namespace AnimalClassifier.Core.Recognitions.Statistics.Models
{
    /// <summary>
    /// The number of recognitions made on one day, in the time zone the day
    /// was requested in.
    /// </summary>
    public class DailyRecognitionCount
    {
        public required DateOnly Date { get; init; }
        public required int Count { get; init; }
    }
}
